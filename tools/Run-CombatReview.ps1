[CmdletBinding()]
param(
    [string] $Player = 'D:\Saban\Builds\Windows-Mono\DevCombat\Saban.DevCombat.exe',
    [string] $OutputDirectory = ('D:\Saban-Tools\Verification\08-combat\review-' + (Get-Date -Format 'yyyyMMdd-HHmmss')),
    [int] $Width = 1600,
    [int] $Height = 900,
    [int] $TimeoutSeconds = 240
)

# Runs the scripted DevCombat check (CombatReviewDriver): one full 90 s battle between two local sides, then the
# next round's Planning. Requires the player's PASS line, its exit code and an exception-free log.
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $Player -PathType Leaf)) { throw "Player not found: $Player" }
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$log = Join-Path $OutputDirectory 'player.log'

$arguments = @('-saban-combat-review', ('"{0}"' -f $OutputDirectory), '-saban-combat-players', '2',
    '-force-d3d11', '-screen-fullscreen', '0', '-screen-width', $Width, '-screen-height', $Height,
    '-logFile', ('"{0}"' -f $log))
$process = Start-Process -FilePath $Player -ArgumentList $arguments -PassThru
if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
    Stop-Process -Id $process.Id -Force
    throw "DevCombat review timed out after $TimeoutSeconds s. Log: $log"
}

$lines = Get-Content -LiteralPath $log -Encoding UTF8
$lines | Where-Object { $_ -match '^\[Saban Combat' -and $_ -notmatch 'order (Move|Attack|Hold|Retreat)' } |
    ForEach-Object { Write-Output $_ }
$exceptions = $lines | Where-Object { $_ -match 'Exception:|NullReference' }
$pass = $lines | Where-Object { $_ -match '^\[Saban Combat Review\] PASS' }
Write-Output "Exit code: $($process.ExitCode); screenshots: $((Get-ChildItem $OutputDirectory -Filter *.png).Count)"
if ($process.ExitCode -ne 0 -or -not $pass -or $exceptions) {
    $exceptions | Select-Object -First 5 | ForEach-Object { Write-Output $_ }
    throw "DevCombat review FAILED. Log: $log"
}
Write-Output "DevCombat review PASS: $OutputDirectory"
