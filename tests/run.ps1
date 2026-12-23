# Every test process uses a separate synthetic profile under bin\Test\runs.
[CmdletBinding()]
param([switch]$Demo)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
& (Join-Path $root 'build.ps1') -Test
$folder=Join-Path $root 'bin\Test'
function Invoke-StationeryCheck([string]$stage,[string]$runId,[int]$expected) {
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName=Join-Path $folder 'DesktopStationery.Tests.exe'
    $info.Arguments='--test'
    $info.WorkingDirectory=$folder
    $info.WindowStyle='Hidden'
    $info.UseShellExecute=$false
    $info.EnvironmentVariables['STATIONERY_TEST_RUN']=$runId
    $info.EnvironmentVariables['STATIONERY_TEST_PHASE']=$stage
    $info.EnvironmentVariables['STATIONERY_DEMO']=$(if($Demo){'1'}else{'0'})
    $app=[Diagnostics.Process]::Start($info)
    if(!$app.WaitForExit(90000)){throw "Test timed out ($stage)"}
    if($app.ExitCode -ne $expected){
        if(Test-Path (Join-Path $folder 'test-error.txt')){Get-Content (Join-Path $folder 'test-error.txt') -TotalCount 16}
        throw "Test failed ($stage), exit code $($app.ExitCode)"
    }
    Write-Output "OK $stage"
}
$session=[Guid]::NewGuid().ToString('N')
Invoke-StationeryCheck interrupt $session 23
Invoke-StationeryCheck shutdown $session 24
Invoke-StationeryCheck restart $session 0
Invoke-StationeryCheck ruled ([Guid]::NewGuid().ToString('N')) 0
Invoke-StationeryCheck regression ([Guid]::NewGuid().ToString('N')) 0
Get-Content (Join-Path $folder 'test-pass.txt')
