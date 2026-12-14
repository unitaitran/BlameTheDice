[CmdletBinding()]
param(
    [string] $Player = 'D:\Saban\Builds\Windows-Mono\Chibi\Saban.DevNetwork.exe',
    [string] $LogDirectory = 'D:\Saban-Tools\Verification\04-chibi',
    [ValidateRange(1024, 65535)]
    [int] $Port = 17857,
    [switch] $SkipMatch,
    # Open the host the way players see it: full screen at the desktop resolution.
    [switch] $FullScreen
)

$ErrorActionPreference = 'Stop'
$playerPath = (Resolve-Path -LiteralPath $Player).Path
$logRoot = [IO.Path]::GetFullPath($LogDirectory)
$runName = 'review-{0}' -f (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
$runDirectory = Join-Path $logRoot $runName
New-Item -ItemType Directory -Path $runDirectory -Force | Out-Null
$hostLog = Join-Path $runDirectory 'host.log'
$guestLog = Join-Path $runDirectory 'guest.log'

function Wait-ForLog([Diagnostics.Process] $Process, [string] $Log, [string] $Message) {
    $deadline = (Get-Date).AddSeconds(100)
    do {
        if ((Test-Path -LiteralPath $Log) -and
            (Select-String -LiteralPath $Log -Pattern $Message -SimpleMatch -Quiet)) { return }
        if ($Process.HasExited) { break }
        Start-Sleep -Milliseconds 250
    } while ((Get-Date) -lt $deadline)
    throw "The player did not log '$Message' in $Log"
}

function Confirm-PlayerExit([Diagnostics.Process] $Process, [string] $Log, [string] $PassMarker) {
    if (-not $Process.WaitForExit(100000) -or $Process.ExitCode -ne 0 -or
        -not (Select-String -LiteralPath $Log -Pattern $PassMarker -SimpleMatch -Quiet)) {
        throw "Player verification failed. Inspect $Log"
    }
}

function Confirm-RenderedImage([string] $Path) {
    $bitmap = [Drawing.Bitmap]::new($Path)
    try {
        for ($row = 1; $row -lt 8; $row++) {
            for ($column = 1; $column -lt 8; $column++) {
                $pixel = $bitmap.GetPixel([int]($bitmap.Width * $column / 8), [int]($bitmap.Height * $row / 8))
                if ($pixel.R -gt 6 -or $pixel.G -gt 6 -or $pixel.B -gt 6) { return }
            }
        }
        throw "The rendered capture is black: $Path"
    }
    finally {
        $bitmap.Dispose()
    }
}

Write-Output "Art review output: $runDirectory"
$screen = if ($FullScreen) { @() } else { @('-screen-fullscreen', '0', '-screen-width', '1600', '-screen-height', '900') }
$hostArguments = @('-force-d3d11') + $screen + @(
    '-logFile', ('"{0}"' -f $hostLog), '-saban-art-review', ('"{0}"' -f $runDirectory), '-saban-art-port', $Port)
if (-not $SkipMatch) { $hostArguments += '-saban-art-match' }

$hostProcess = $null
$guestProcess = $null
try {
    $hostProcess = Start-Process -FilePath $playerPath -ArgumentList $hostArguments -WindowStyle Normal -PassThru

    if (-not $SkipMatch) {
        Wait-ForLog $hostProcess $hostLog '[Saban Art Review] waiting for loopback guest'
        $guestArguments = @('-batchmode', '-nographics', '-logFile', ('"{0}"' -f $guestLog),
            '-saban-smoke', 'client', $Port, '-saban-name', 'Guest')
        $guestProcess = Start-Process -FilePath $playerPath -ArgumentList $guestArguments -WindowStyle Hidden -PassThru
    }

    Confirm-PlayerExit $hostProcess $hostLog '[Saban Art Review] PASS'
    if ($guestProcess) { Confirm-PlayerExit $guestProcess $guestLog '[Saban Smoke] PASS' }

    $expectedImages = @(1..10 | ForEach-Object { '{0:00}-lobby-{1:00}.png' -f $_, ($_ - 1) })
    $expectedImages += '00-home.png'
    if (-not $SkipMatch) { $expectedImages += '11-match.png', '12-returned-lobby.png' }

    Add-Type -AssemblyName System.Drawing
    foreach ($image in $expectedImages) {
        $artifact = Get-Item -LiteralPath (Join-Path $runDirectory $image) -ErrorAction SilentlyContinue
        if (-not $artifact -or $artifact.Length -eq 0) { throw "Missing capture '$image' in $runDirectory" }
        Confirm-RenderedImage $artifact.FullName
    }

    Write-Output ('Art review PASS, {0} PNGs in {1}' -f $expectedImages.Count, $runDirectory)
}
finally {
    foreach ($process in @($hostProcess, $guestProcess)) {
        if ($process -and -not $process.HasExited) { Stop-Process -Id $process.Id -Confirm:$false }
    }
}
