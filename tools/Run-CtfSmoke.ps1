[CmdletBinding()]
param(
    [string] $Player = 'D:\Saban\Builds\Windows-Mono\CtfNetwork\Saban.DevNetwork.exe',
    [string] $LogDirectory = 'D:\Saban-Tools\Verification\06-ctf-net\smoke',
    [int] $Port = 17851,
    [double] $CtfSeconds = 20,
    [double] $ResultsSeconds = 4,
    [double] $PlanningSeconds = 3,
    [int] $TimeoutSeconds = 720,
    # Show the host and slot 3 in windows and save screenshots of the first run into $LogDirectory\shots.
    [switch] $Windowed
)

# Steps 06-07 on one PC: host + 5 clients play all six rounds of a match with scripted intents (NetworkSmoke
# -saban-ctf-checks): each round's CTF run, then its Draft. Slot 6 idles through the first Draft and quits while
# carrying a flag in the last run, so its last Draft turns pass automatically.
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $Player -PathType Leaf)) { throw "Player build not found: $Player" }
New-Item -ItemType Directory -Path $LogDirectory -Force | Out-Null
Get-ChildItem -LiteralPath $LogDirectory -Filter '*.log' | Remove-Item -Confirm:$false

$culture = [Globalization.CultureInfo]::InvariantCulture
$timing = @('-saban-ctf-checks', '-saban-ctf-seconds', $CtfSeconds.ToString($culture))
$processes = [ordered]@{}
$shots = Join-Path $LogDirectory 'shots'
function Start-Role([string] $Name, [string[]] $Arguments) {
    $log = Join-Path $LogDirectory "$Name.log"
    $quoted = $Arguments | ForEach-Object { if ("$_" -match '\s') { '"{0}"' -f $_ } else { "$_" } }
    $display = @('-batchmode', '-nographics')
    $style = 'Hidden'
    if ($Windowed -and $Name -in @('slot1', 'slot3')) {
        $style = 'Normal'
        $display = @('-force-d3d11', '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720',
            '-saban-capture', ('"{0}"' -f $shots))
    }
    $all = $display + @('-logFile', ('"{0}"' -f $log), '-saban-smoke') + $quoted
    $processes[$Name] = Start-Process -FilePath $Player -ArgumentList $all -WindowStyle $style -PassThru
}

function Wait-Log([string] $Name, [string] $Pattern) {
    $log = Join-Path $LogDirectory "$Name.log"
    $deadline = (Get-Date).AddSeconds(60)
    while ((Get-Date) -lt $deadline) {
        if ((Test-Path -LiteralPath $log) -and (Select-String -LiteralPath $log -Pattern $Pattern -SimpleMatch -Quiet)) { return }
        Start-Sleep -Milliseconds 250
    }
    throw "Timed out waiting for '$Pattern' in $Name.log"
}

$names = @('Chủ phòng', 'An', 'Bình', 'Chi', 'Dũng', 'Én')
try {
    Start-Role 'slot1' (@('host', $Port, '6', '-saban-name', $names[0], '-saban-results-seconds',
        $ResultsSeconds.ToString($culture), '-saban-planning-seconds', $PlanningSeconds.ToString($culture)) + $timing)
    Wait-Log 'slot1' 'approved slot=1'
    for ($slot = 2; $slot -le 6; $slot++) {
        Start-Role "slot$slot" (@('client', $Port, '-saban-name', $names[$slot - 1]) + $timing)
        Wait-Log 'slot1' "approved slot=$slot"
    }
    foreach ($name in @($processes.Keys)) {
        if (-not $processes[$name].WaitForExit($TimeoutSeconds * 1000)) { throw "$name did not exit" }
    }
}
finally {
    foreach ($process in $processes.Values) {
        if (-not $process.HasExited) { Stop-Process -Id $process.Id -Confirm:$false }
    }
}

$failed = $false
foreach ($name in $processes.Keys) {
    $log = Join-Path $LogDirectory "$name.log"
    $result = Select-String -LiteralPath $log -Pattern '[Saban Smoke] PASS', '[Saban Smoke] FAIL' -SimpleMatch |
        Select-Object -Last 1
    Write-Output ('{0,-6} exit={1} {2}' -f $name, $processes[$name].ExitCode, ($result.Line -replace '^.*\[Saban Smoke\] ', ''))
    if ($processes[$name].ExitCode -ne 0 -or -not $result -or $result.Line -notmatch 'PASS') { $failed = $true }
    $exception = Select-String -LiteralPath $log -CaseSensitive -Pattern '^\s*(?:[\w.]+\.)?\w*Exception:' |
        Select-Object -First 1
    if ($exception) {
        Write-Output ('{0,-6} exception at line {1}: {2}' -f $name, $exception.LineNumber, $exception.Line.Trim())
        $failed = $true
    }
}

# Every peer must have read the same server result for every run it finished.
for ($round = 1; $round -le 6; $round++) {
    $finals = Get-ChildItem -LiteralPath $LogDirectory -Filter 'slot*.log' |
        Select-String -Pattern "\[Saban CTF Smoke\] slot=\d t=[-0-9.]+ round $round final (\S+)" |
        ForEach-Object { $_.Matches[0].Groups[1].Value }
    $distinct = @($finals | Sort-Object -Unique)
    Write-Output ("run {0}: {1} peers, results {2}" -f $round, @($finals).Count, ($distinct -join ' | '))
    $expectedPeers = if ($round -eq 6) { 5 } else { 6 }
    if (@($finals).Count -ne $expectedPeers -or $distinct.Count -ne 1) { $failed = $true }
}

# Every peer must have seen the same tickets and stock at the end of every Draft.
for ($round = 1; $round -le 6; $round++) {
    $summaries = Get-ChildItem -LiteralPath $LogDirectory -Filter 'slot*.log' |
        Select-String -Pattern "\[Saban CTF Smoke\] slot=\d t=[-0-9.]+ draft $round summary (.+)$" |
        ForEach-Object { $_.Matches[0].Groups[1].Value.Trim() }
    $distinct = @($summaries | Sort-Object -Unique)
    Write-Output ("draft {0}: {1} peers, {2}" -f $round, @($summaries).Count, ($distinct -join ' | '))
    $expectedPeers = if ($round -eq 6) { 5 } else { 6 }
    if (@($summaries).Count -ne $expectedPeers -or $distinct.Count -ne 1) { $failed = $true }
}

$server = Join-Path $LogDirectory 'slot1.log'
$serverChecks = @(
    @{ Label = 'draft stock stays 7N'; Pattern = 'ends; .* units 42 \(7N = 42\)'; Count = 6 },
    @{ Label = 'idle/absent turns auto-pass'; Pattern = 'slot 6 auto-pass'; Count = 4 }
)
foreach ($check in $serverChecks) {
    $count = @(Select-String -LiteralPath $server -Pattern $check.Pattern).Count
    Write-Output ('{0,-34} {1} (need {2})' -f $check.Label, $count, $check.Count)
    if ($count -lt $check.Count) { $failed = $true }
}

$checks = @(
    @{ Label = 'draft: out of turn refused'; Pattern = 'draft 1 buy out of turn: .* -> WrongTurn'; Count = 1 },
    @{ Label = 'draft: replay buys once'; Pattern = 'draft 1 same RequestId again: .* -> Bought'; Count = 5 },
    @{ Label = 'draft: not enough tickets'; Pattern = 'mortar without enough tickets: .* -> NotEnoughTickets'; Count = 1 },
    @{ Label = 'draft: sold out'; Pattern = 'buy Scout: .* -> SoldOut'; Count = 1 },
    @{ Label = 'draft: army full'; Pattern = 'buy \w+: .* -> ArmyFull'; Count = 1 },
    @{ Label = 'draft: return to stock'; Pattern = 'return scout #\d+: .* -> Returned'; Count = 1 },
    @{ Label = 'draft: idle turns'; Pattern = 'draft 1 idles on turn'; Count = 2 },
    @{ Label = 'contention: one winner'; Pattern = 'won the contention for flag 3'; Count = 1 },
    @{ Label = 'contention: one loser'; Pattern = 'lost the contention for flag 3'; Count = 1 },
    @{ Label = 'wrong avatar refused'; Pattern = 'avatar=\d request=\d+ -> WrongOwner'; Count = 2 },
    @{ Label = 'replayed RequestId refused'; Pattern = 'same RequestId again: .* -> Replay'; Count = 1 },
    @{ Label = 'tag landed'; Pattern = 'tag the carrier: .* -> Accepted'; Count = 1 },
    @{ Label = 'late action refused'; Pattern = 'action after the deadline: .* -> Late'; Count = 1 },
    @{ Label = 'no move or score after deadline'; Pattern = 'walking home after the deadline moved nothing'; Count = 1 },
    @{ Label = 'rate limit'; Pattern = 'action flood: ([5-9]|10) of 10 rate-limited, 0 accepted'; Count = 1 },
    @{ Label = 'leaver drop seen by peers'; Pattern = 'slot 6 left; flag 1 dropped'; Count = 5 },
    @{ Label = 'clean starts'; Pattern = 'clean start'; Count = 35 }
)
foreach ($check in $checks) {
    $count = @(Get-ChildItem -LiteralPath $LogDirectory -Filter 'slot*.log' |
        Select-String -Pattern $check.Pattern).Count
    Write-Output ('{0,-34} {1} (need {2})' -f $check.Label, $count, $check.Count)
    if ($count -lt $check.Count) { $failed = $true }
}

if ($failed) { throw 'CTF network smoke failed; inspect the logs.' }
Write-Output 'CTF network smoke PASS'
