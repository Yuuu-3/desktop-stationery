# Windows PowerShell 5.1 or PowerShell 7, with .NET Framework 4.8 installed.
[CmdletBinding()]
param([switch]$Test)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$framework = @('Framework64', 'Framework') |
    ForEach-Object { Join-Path $env:WINDIR "Microsoft.NET\$_\v4.0.30319" } |
    Where-Object { Test-Path -LiteralPath (Join-Path $_ 'csc.exe') } |
    Select-Object -First 1
if (-not $framework) {
    throw 'Cannot find the .NET Framework compiler. Use a Windows machine with .NET Framework 4.8.'
}

$config = if ($Test) { 'Test' } else { 'Release' }
$exe = if ($Test) { 'DesktopStationery.Tests.exe' } else { 'DesktopStationery.exe' }
$output = Join-Path $PSScriptRoot "bin\$config"
$program = Join-Path $output $exe
$sources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File)
$options = @('/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/codepage:65001')
if ($Test) {
    $sources += Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'tests') -Filter '*.cs' -File
    $options += '/define:TEST'
}

$options += "/out:$program"
$options += "/win32icon:$PSScriptRoot\assets\icon.ico"
$options += "/resource:$PSScriptRoot\locales\en.json,DesktopStationery.en.json"
foreach ($name in 'System', 'System.Core', 'System.Drawing', 'System.Runtime.Serialization',
                  'System.Web.Extensions', 'System.Windows.Forms', 'System.Xaml', 'System.Xml', 'System.Xml.Linq') {
    $options += "/reference:$framework\$name.dll"
}
foreach ($name in 'PresentationCore', 'PresentationFramework', 'WindowsBase') {
    $options += "/reference:$framework\WPF\$name.dll"
}

[System.IO.Directory]::CreateDirectory($output) | Out-Null
& (Join-Path $framework 'csc.exe') @options $sources.FullName
if ($LASTEXITCODE -ne 0) { throw "C# build failed ($LASTEXITCODE)." }

# Only ship the paper textures and translations. Never copy the working folder.
foreach ($entry in @{'assets\papers' = '*.png'; 'locales' = '*.json'}.GetEnumerator()) {
    $destination = Join-Path $output $entry.Key
    [System.IO.Directory]::CreateDirectory($destination) | Out-Null
    $files = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot $entry.Key) -Filter $entry.Value -File)
    if (!$files.Count) { throw "Missing resources in $($entry.Key)." }
    foreach ($file in $files) {
        Copy-Item -LiteralPath $file.FullName -Destination $destination -Force
    }
}
Write-Output $program
