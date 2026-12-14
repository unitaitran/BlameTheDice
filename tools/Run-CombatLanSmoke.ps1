[CmdletBinding()]
param(
    [string] $Player = 'D:\Saban\Builds\Windows-Mono\CombatLAN\Saban.DevNetwork.exe',
    [string] $OutputDirectory = ('D:\Saban-Tools\Verification\09-combat\smoke-' + (Get-Date -Format yyyyMMdd-HHmmss)),
    [ValidateRange(1024, 65535)] [int] $Port = 17909,
    [ValidateRange(3, 6)] [int] $Players = 3,
    [switch] $ShowHost
)

$ErrorActionPreference = 'Stop'
$playerPath = (Resolve-Path -LiteralPath $Player).Path
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$processes = @()
try {
    for ($index = 0; $index -lt $Players; $index++) {
        $log = Join-Path $OutputDirectory "peer-$index.log"
        $role = if ($index -eq 0) { @('host', $Port, $Players) } else { @('client', $Port) }
        $arguments = @('-saban-smoke') + $role + @('-saban-name', "Smoke$index", '-saban-combat-checks',
            '-saban-ctf-seconds', '3', '-saban-planning-seconds', '6', '-saban-results-seconds', '12', '-logFile', ('"{0}"' -f $log))
        if ($index -eq 0 -and $ShowHost) {
            $arguments += @('-force-d3d11', '-saban-combat-capture', ('"{0}"' -f $OutputDirectory))
            $windowStyle = 'Normal'
        } else {
            $arguments += @('-batchmode', '-nographics')
            $windowStyle = 'Hidden'
        }
        $process = Start-Process -FilePath $playerPath -ArgumentList $arguments -WindowStyle $windowStyle -PassThru
        $processes += $process
        if ($index -eq 0) {
            $deadline = (Get-Date).AddSeconds(40)
            while (!(Test-Path -LiteralPath $log) -or !(Select-String -LiteralPath $log -SimpleMatch "[Saban LAN] host" -Quiet)) {
                if ($process.HasExited -or (Get-Date) -ge $deadline) { throw "Host did not open the room. See $log" }
                Start-Sleep -Milliseconds 250
            }
        }
    }

    $deadline = (Get-Date).AddMinutes(4)
    $results = @()
    for ($index = 0; $index -lt $Players; $index++) {
        $log = Join-Path $OutputDirectory "peer-$index.log"
        $left = [int] [Math]::Max(0, ($deadline - (Get-Date)).TotalMilliseconds)
        if (!$processes[$index].WaitForExit($left) -or $processes[$index].ExitCode -ne 0) {
            throw "Combat peer $index failed. See $log"
        }
        $lines = Get-Content -LiteralPath $log -Encoding UTF8
        $result = @($lines | Where-Object { $_ -match '^\[Saban Combat Smoke\] slot=\d+ RESULT ' })
        if ($result.Count -ne 1 -or !($lines -match '^\[Saban Combat Smoke\] slot=\d+ PASS') -or
            ($lines -match '^\s*(?:[\w.]+\.)?\w*Exception:')) {
            throw "Missing combat evidence or exception in $log"
        }
        $results += ($result[0] -replace '^.* RESULT ', '')
        $lines | Where-Object { $_ -match '^\[Saban Combat Smoke\] ' }
    }
    if (($results | Sort-Object -Unique).Count -ne 1) { throw 'Peers disagree on the authoritative outcome.' }
    Write-Output "Combat LAN smoke PASS, $Players peers. $OutputDirectory"
}
finally {
    foreach ($process in $processes) {
        if (!$process.HasExited) { Stop-Process -Id $process.Id -Force }
    }
}
