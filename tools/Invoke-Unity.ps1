[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('Scaffold', 'Validate', 'EditMode', 'PlayMode')]
    [string] $Action,

    [string] $EditorPath = 'D:\Unity\6000.7.0f1\Editor\Unity.exe',
    [string] $LogDirectory = 'D:\Saban-Tools\Verification'
)

$ErrorActionPreference = 'Stop'
$projectPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\Game'))
if (-not (Test-Path -LiteralPath $EditorPath -PathType Leaf)) {
    throw "Unity Editor not found: $EditorPath"
}
if (-not (Test-Path -LiteralPath (Join-Path $projectPath 'ProjectSettings\ProjectVersion.txt'))) {
    throw "No Unity project found at $projectPath"
}

New-Item -ItemType Directory -Path $LogDirectory -Force | Out-Null
$runName = '{0}-{1}' -f $Action.ToLowerInvariant(), (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
$logPath = Join-Path $LogDirectory ($runName + '.log')
$resultPath = Join-Path $LogDirectory ($runName + '.xml')

# Start-Process joins ArgumentList with spaces; quote file paths explicitly.
$unityArguments = @('-batchmode', '-nographics', '-projectPath', ('"{0}"' -f $projectPath),
    '-logFile', ('"{0}"' -f $logPath))
switch ($Action) {
    'Scaffold' {
        $unityArguments += @('-quit', '-executeMethod', 'Saban.Editor.ProjectScaffold.Generate')
    }
    'Validate' {
        $unityArguments += @('-quit', '-executeMethod', 'Saban.Editor.ProjectScaffold.Validate')
    }
    default {
        # -quit would exit before asynchronous Test Runner work completes.
        $unityArguments += @('-runTests', '-testPlatform', $Action,
            '-testResults', ('"{0}"' -f $resultPath))
    }
}

Write-Output "Unity action: $Action"
Write-Output "Log: $logPath"
$unityProcess = Start-Process -FilePath $EditorPath -ArgumentList $unityArguments `
    -WindowStyle Hidden -PassThru
$unityProcess.WaitForExit()
Write-Output "Unity exit code: $($unityProcess.ExitCode)"
if ($unityProcess.ExitCode -ne 0) {
    throw "Unity $Action failed. Inspect the local log: $logPath"
}

if ($Action -in @('EditMode', 'PlayMode')) {
    if (-not (Test-Path -LiteralPath $resultPath)) {
        throw 'Unity exited without producing a test result file.'
    }
    [xml] $testResults = Get-Content -LiteralPath $resultPath -Raw
    $summary = $testResults.'test-run'
    Write-Output "Tests: result=$($summary.result) total=$($summary.total) passed=$($summary.passed) failed=$($summary.failed)"
    Write-Output "Results: $resultPath"
    if ($summary.result -ne 'Passed' -or [int] $summary.total -lt 1) {
        throw 'The test run did not pass with at least one executed test.'
    }
}
