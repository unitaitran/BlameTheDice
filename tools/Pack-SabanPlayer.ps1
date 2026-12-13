[CmdletBinding()]
param(
  [Parameter(Mandatory)][string]$PlayerDirectory,
  [Parameter(Mandatory)][string]$Archive
)
$ErrorActionPreference='Stop'
$dir=[IO.Path]::GetFullPath($PlayerDirectory).TrimEnd('\')
$dest=[IO.Path]::GetFullPath($Archive)
$prefix=$dir+'\'
$name=Split-Path -Leaf $dir
if(Test-Path -LiteralPath $dest){throw "Refusing to overwrite $dest"}
if($dest.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase)){throw "Archive must be a sibling, not inside player directory"}
$playerBase=if(Test-Path -LiteralPath (Join-Path $dir 'BlameTheDice.exe') -PathType Leaf){'BlameTheDice'}else{'Saban'}
foreach($file in @("$playerBase.exe",'build-info.json',"${playerBase}_Data",'MonoBleedingEdge','UnityPlayer.dll')){
 if(-not (Test-Path -LiteralPath (Join-Path $dir $file))){throw "Missing runtime file: $file"}
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$io=[IO.File]::Open($dest,[IO.FileMode]::CreateNew)
try{
 $zip=[IO.Compression.ZipArchive]::new($io,[IO.Compression.ZipArchiveMode]::Create,$true)
 try{
  foreach($file in Get-ChildItem -LiteralPath $dir -File -Recurse -Force){
   if((-not $file.FullName.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase)) -or
       ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "Unexpected file outside player tree"}
   $entry=$file.FullName.Substring($prefix.Length).Replace('\','/')
   if($entry -match '(^|/)[^/]*_BackUpThisFolder_ButDontShipItWithYourGame(/|$)'){continue}
   [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,
        "$name/$entry",[IO.Compression.CompressionLevel]::Optimal)
  }
 }finally{$zip.Dispose()}
}finally{$io.Dispose()}
$read=[IO.Compression.ZipFile]::OpenRead($dest)
try{
 if(-not $read.GetEntry("$name/$playerBase.exe") -or -not $read.GetEntry("$name/build-info.json") -or
    @($read.Entries|Where-Object FullName -Match 'ButDontShipIt').Count -gt 0 -or
    @($read.Entries|Where-Object FullName -Like "$name/MonoBleedingEdge/*").Count -eq 0){
    throw 'Incomplete runtime archive or unexpected debug backup'
 }
}finally{$read.Dispose()}
$hash=Get-FileHash -Algorithm SHA256 -LiteralPath $dest
"$($hash.Hash)  $(Split-Path -Leaf $dest)"|Set-Content -Encoding ASCII -LiteralPath "$dest.sha256"
"Archive: $dest"
"Bytes: $((Get-Item -LiteralPath $dest).Length)"
"SHA256: $($hash.Hash)"