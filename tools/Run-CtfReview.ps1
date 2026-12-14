[CmdletBinding()]
param(
    [string] $Player = 'D:\Saban\Builds\Windows-Mono\DevCTF\Saban.DevCTF.exe',
    [string] $OutputDirectory = ('D:\Saban-Tools\Verification\05-ctf\review-' + (Get-Date -Format 'yyyyMMdd-HHmmss')),
    [int] $TimeoutSeconds = 150
)

# Runs the scripted DevCTF check (CtfReviewDriver) in a visible 1600x900 DX11 window, then requires the
# player's PASS line, its exit code and an exception-free log. Screenshots land in OutputDirectory.
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $Player -PathType Leaf)) { throw "Player not found: $Player" }
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$log = Join-Path $OutputDirectory 'player.log'

$arguments = @('-saban-ctf-review', ('"{0}"' -f $OutputDirectory), '-saban-ctf-players', '6',
    '-force-d3d11', '-screen-fullscreen', '0', '-screen-width', '1600', '-screen-height', '900',
    '-logFile', ('"{0}"' -f $log))
$process = Start-Process -FilePath $Player -ArgumentList $arguments -PassThru
if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
    Stop-Process -Id $process.Id -Force
    throw "DevCTF review timed out after $TimeoutSeconds s. Log: $log"
}

$lines = Get-Content -LiteralPath $log -Encoding UTF8
$lines | Where-Object { $_ -match '^\[Saban CTF' } | ForEach-Object { Write-Output $_ }
$exceptions = $lines | Where-Object { $_ -match 'Exception:|NullReference' }
$pass = $lines | Where-Object { $_ -match '^\[Saban CTF Review\] PASS' }
Write-Output "Exit code: $($process.ExitCode); screenshots: $((Get-ChildItem $OutputDirectory -Filter *.png).Count)"
if ($process.ExitCode -ne 0 -or -not $pass -or $exceptions) {
    $exceptions | Select-Object -First 5 | ForEach-Object { Write-Output $_ }
    throw "DevCTF review FAILED. Log: $log"
}
Write-Output "DevCTF review PASS: $OutputDirectory"
