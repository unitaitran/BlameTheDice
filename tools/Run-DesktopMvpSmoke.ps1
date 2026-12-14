[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Player,
    [ValidateRange(2,6)] [int] $Players = 6,
    [ValidateRange(1024,65535)] [int] $Port = 18141,
    [string] $LogRoot = (Join-Path $PSScriptRoot '..\docs\verification\desktop-mvp-runs'),
    [ValidateRange(120,900)] [int] $TimeoutSeconds = 420
)

# A same-machine regression, not a six-machine LAN or normal-duration acceptance test.
# FullMatchSmoke observes two six-round matches and returns every client to the same room.
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath $Player).Path
$root = [IO.Path]::GetFullPath($LogRoot)
$dir = Join-Path $root (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
New-Item -ItemType Directory -Path $dir | Out-Null
$owned = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()
function Start-Peer([string]$role,[string]$file,[string[]]$extra) {
    $log = Join-Path $dir $file
    $flags = @('-batchmode','-nographics','-logFile', ('"{0}"' -f $log), '-saban-smoke',$role,"$Port") +
        $extra + @('-saban-full-match','-saban-developer-timing')
    $owned.Add((Start-Process -FilePath $exe -ArgumentList $flags -PassThru -WindowStyle Hidden))
}
try {
    Start-Peer host host.log @("$Players")
    Start-Sleep -Seconds 3
    foreach ($i in 1..($Players - 1)) { Start-Peer client "guest-$i.log" @() }
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    foreach ($p in $owned) {
        $remaining = [int][Math]::Max(0, ($deadline - (Get-Date)).TotalMilliseconds)
        if (!$p.WaitForExit($remaining) -or $p.ExitCode -ne 0) { throw "Player $($p.Id) failed. Evidence: $dir" }
    }
    $logs = Get-ChildItem -LiteralPath $dir -Filter '*.log'
    $pass = @($logs | Select-String -SimpleMatch '[Saban Smoke] PASS')
    $finals = @($logs | Select-String -SimpleMatch '[Saban Full] FINAL')
    $distinct = @($finals | ForEach-Object { $_.Line.Trim() } | Sort-Object -Unique)
    if ($pass.Count -ne $Players -or $finals.Count -ne 2 * $Players -or $distinct.Count -ne 2) {
        throw "Unexpected result counts: PASS=$($pass.Count), finals=$($finals.Count), distinct=$($distinct.Count). Evidence: $dir"
    }
    "PASS: $Players local processes, two matches, six rounds each."
    $distinct
    "Evidence: $dir"
}
finally {
    foreach ($p in $owned) { if (!$p.HasExited) { Stop-Process -Id $p.Id -Confirm:$false } }
}
