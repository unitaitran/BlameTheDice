$ErrorActionPreference='Stop'
$dir=Join-Path ([IO.Path]::GetTempPath()) ('blame-reconnect-'+[Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($dir)|Out-Null
foreach($name in @('SeatReservations.cs','Program.cs','ReconnectPrototype.csproj')){
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $dir
}
& dotnet run --project (Join-Path $dir 'ReconnectPrototype.csproj')
if($LASTEXITCODE -ne 0){throw "Reconnect prototype tests failed (exit $LASTEXITCODE)."}

