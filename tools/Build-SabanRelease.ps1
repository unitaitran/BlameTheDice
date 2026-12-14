[CmdletBinding()]
param(
    [string] $EditorPath = "D:\Unity\6000.7.0f1\Editor\Unity.exe",
    [ValidatePattern('^[a-zA-Z0-9_-]+$')][string] $Tag = ("RC-" + (Get-Date -Format "yyyyMMdd-HHmmss"))
)

$ErrorActionPreference = "Stop"
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$buildRoot = Join-Path $root "Builds\Windows-Mono"
$out = Join-Path $buildRoot $Tag
$exe = Join-Path $out "Saban.exe"
$archive = "$out-Player.zip"
$evidence = Join-Path $root "docs\verification\16-$Tag"
if (Test-Path $out) { throw "Build output already exists: $out" }
if (Test-Path $archive) { throw "Archive already exists: $archive" }
if (Test-Path $evidence) { throw "Evidence already exists: $evidence" }
if (-not (Test-Path -LiteralPath $EditorPath -PathType Leaf)) { throw "Unity Editor not found" }
if (Get-Process Unity -ErrorAction SilentlyContinue) { throw "Close the active Unity Editor before building." }
New-Item -Path $evidence -ItemType Directory | Out-Null
$log = Join-Path $evidence "build.log"
$project = Join-Path $root "Game"
$editorArgs = @("-batchmode", "-force-d3d11", "-quit", "-buildTarget", "Win64",
    "-projectPath", ('"{0}"' -f $project), "-executeMethod", "Saban.Editor.NetworkScaffold.BuildRelease",
    "-saban-output", ('"{0}"' -f $exe), "-logFile", ('"{0}"' -f $log))
$proc = Start-Process -FilePath $EditorPath -ArgumentList $editorArgs -PassThru -WindowStyle Hidden
if (-not $proc.WaitForExit(840000)) { Stop-Process -Id $proc.Id; throw "Unity build timed out: $log" }
if ($proc.ExitCode -ne 0) { throw "Unity build failed: $log" }
$meta = Get-Content -LiteralPath (Join-Path $out "build-info.json") -Raw | ConvertFrom-Json
if ($meta.backend -ne "Mono" -or $meta.target -ne "StandaloneWindows64" -or $meta.development) { throw "Unexpected release profile" }
foreach ($entry in @("Saban.exe", "Saban_Data", "MonoBleedingEdge", "UnityPlayer.dll")) {
    if (-not (Test-Path -LiteralPath (Join-Path $out $entry))) { throw "Missing player content: $entry" }
}
& (Join-Path $PSScriptRoot "Pack-SabanPlayer.ps1") -PlayerDirectory $out -Archive $archive
