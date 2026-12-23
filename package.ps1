[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$stage=Join-Path $PSScriptRoot 'bin\Release'
$exe=Join-Path $stage 'DesktopStationery.exe'
if(!(Test-Path -LiteralPath $exe)){throw 'Run build.ps1 first.'}
$version=(Get-Item -LiteralPath $exe).VersionInfo.ProductVersion
$folder=Join-Path $PSScriptRoot 'bin\packages'
[System.IO.Directory]::CreateDirectory($folder) | Out-Null
$dest=Join-Path $folder "DesktopStationery-$version-Windows.zip"
$files=[ordered]@{'DesktopStationery.exe'=$exe;'QuickStart.txt'=(Join-Path $PSScriptRoot 'docs\QuickStart.txt')}
foreach($notice in 'LICENSE','ASSETS.md'){
    $files[$notice]=Join-Path $PSScriptRoot $notice
}
$names=@('纯色纸') + @(1..5 | ForEach-Object {"方格纸-$_"}) + @(1..5 | ForEach-Object {"作业纸-$_"})
foreach($name in $names){
    $key="assets/papers/$name.png"
    $files[$key]=Join-Path $stage $key
}
foreach($code in 'zh-Hans','zh-Hant','ja','ko','en'){
    $key="locales/$code.json"
    $files[$key]=Join-Path $stage $key
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.IO.Compression
foreach($source in $files.Values){
    if(!(Test-Path -LiteralPath $source -PathType Leaf)){throw "Missing file $source"}
}
$stream=[System.IO.File]::Open($dest,[System.IO.FileMode]::Create)
try{
    $zip=New-Object System.IO.Compression.ZipArchive($stream,[System.IO.Compression.ZipArchiveMode]::Create,$false,[System.Text.Encoding]::UTF8)
    try{
        foreach($file in $files.GetEnumerator()){
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.Value,$file.Key) | Out-Null
        }
    }finally{$zip.Dispose()}
}finally{$stream.Dispose()}
Write-Output $dest
