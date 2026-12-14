[CmdletBinding()]
param(
    [string] $Player = 'D:\Saban\Builds\Windows-Mono\DevNetwork\Saban.DevNetwork.exe',
    [string] $LogDirectory = 'D:\Saban-Tools\Verification\04-lobby',
    [int] $Port = 17841,
    [int] $TimeoutSeconds = 240
)

# Step 04 lobby scenario on one PC: host + 5 clients, a duplicate identity, a leaver whose slot is reused,
# two simultaneous joins for the last seat, a client Start attempt and a join after the match started.
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $Player -PathType Leaf)) { throw "Player build not found: $Player" }
New-Item -ItemType Directory -Path $LogDirectory -Force | Out-Null
Get-ChildItem -LiteralPath $LogDirectory -Filter '*.log' | Remove-Item -Confirm:$false

$processes = [ordered]@{}
function Start-Role([string] $Name, [string[]] $Arguments) {
    $log = Join-Path $LogDirectory "$Name.log"
    # Start-Process joins arguments with spaces, so quote any value that contains one.
    $quoted = $Arguments | ForEach-Object { if ("$_" -match '\s') { '"{0}"' -f $_ } else { "$_" } }
    $all = @('-batchmode', '-nographics', '-logFile', ('"{0}"' -f $log), '-saban-smoke') + $quoted
    $processes[$Name] = Start-Process -FilePath $Player -ArgumentList $all -WindowStyle Hidden -PassThru
}

function Wait-Log([string] $Name, [string] $Pattern, [int] $Count = 1) {
    $log = Join-Path $LogDirectory "$Name.log"
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if ((Test-Path -LiteralPath $log) -and
            @(Select-String -LiteralPath $log -Pattern $Pattern -SimpleMatch).Count -ge $Count) { return }
        Start-Sleep -Milliseconds 250
    }
    throw "Timed out waiting for '$Pattern' x$Count in $Name.log"
}

function Wait-Exit([string] $Name) {
    if (-not $processes[$Name].WaitForExit($TimeoutSeconds * 1000)) { throw "$Name did not exit" }
}

$sharedIdentity = '6f1d2c3b-0a4e-4b5c-9d8e-112233445566'
try {
    Start-Role 'host' @('host', $Port, '6', '-saban-name', 'Chủ phòng', '-saban-hold', '12')
    Wait-Log 'host' 'approved slot=1'

    Start-Role 'a' @('client', $Port, '-saban-name', 'An', '-saban-identity', $sharedIdentity,
        '-saban-try-start', '-saban-sample-checks')
    Wait-Log 'host' 'approved slot=2'
    Start-Role 'b' @('client', $Port, '-saban-name', 'Minh')
    Wait-Log 'host' 'approved slot=3'
    Start-Role 'c' @('client', $Port, '-saban-name', 'minh')
    Wait-Log 'host' 'approved slot=4'

    Start-Role 'dup' @('reject', $Port, 'DuplicateIdentity', '-saban-name', 'Bản sao', '-saban-identity', $sharedIdentity)
    Wait-Exit 'dup'

    Start-Role 'leaver' @('leaver', $Port, '-saban-name', 'Rời sớm')
    Wait-Exit 'leaver'
    Wait-Log 'host' 'left slot=5'
    Start-Role 'd' @('client', $Port, '-saban-name', 'Dũng')
    Wait-Log 'host' 'approved slot=5' 2

    # Both processes request the last seat at once; approval must admit exactly one.
    Start-Role 'e' @('client', $Port, '-saban-name', 'Én', '-saban-allow-full')
    Start-Role 'f' @('client', $Port, '-saban-name', 'Phong', '-saban-allow-full')

    Wait-Log 'host' 'match started'
    Start-Role 'late' @('reject', $Port, 'MatchInProgress', '-saban-name', 'Đến muộn')

    foreach ($name in @($processes.Keys)) { Wait-Exit $name }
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
    Write-Output ('{0,-7} exit={1} {2}' -f $name, $processes[$name].ExitCode, ($result.Line -replace '^.*\[Saban Smoke\] ', ''))
    if ($processes[$name].ExitCode -ne 0) { $failed = $true }
    $exception = Select-String -LiteralPath $log -CaseSensitive -Pattern '^\s*(?:[\w.]+\.)?\w*Exception:' |
        Select-Object -First 1
    if ($exception) {
        Write-Output ('{0,-7} exception at line {1}: {2}' -f $name, $exception.LineNumber, $exception.Line.Trim())
        $failed = $true
    }
}

$full = @('e', 'f' | Where-Object {
    Select-String -LiteralPath (Join-Path $LogDirectory "$_.log") -Pattern 'Concurrent join refused' -SimpleMatch })
Write-Output "Concurrent last-seat joins refused as full: $($full.Count) of 2"
if ($full.Count -ne 1) { $failed = $true }

$matchIds = Get-ChildItem -LiteralPath $LogDirectory -Filter '*.log' | Select-String -Pattern 'match=([0-9a-f]{32}) seed=(\d+)' |
    ForEach-Object { $_.Matches[0].Groups[1].Value + '/' + $_.Matches[0].Groups[2].Value } | Sort-Object -Unique
Write-Output "Distinct match id/seed pairs seen by peers: $(@($matchIds).Count)"
if (@($matchIds).Count -ne 1) { $failed = $true }

if ($failed) { throw 'Lobby smoke failed; inspect the logs.' }
Write-Output 'Lobby smoke PASS'
