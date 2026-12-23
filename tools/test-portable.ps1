# Verify the shipped archive from a new path and an isolated rider profile.
[CmdletBinding()]
param([string]$Archive)
if (!$Archive) { $Archive=Join-Path $PSScriptRoot '..\artifacts\CyclingSimulator-1.6.0-portable-win-x64.zip' }
$ErrorActionPreference='Stop'
$root=Join-Path $env:TEMP ('cycling-verify-'+[guid]::NewGuid().ToString('N'))
$program=Join-Path $root 'app'
$profilePath=Join-Path $root 'ride'
$previous=$env:CYCLINGSIMULATOR_DATA_DIR
New-Item $profilePath -ItemType Directory | Out-Null
New-Item (Join-Path $profilePath 'isolated-ui-test') -ItemType File | Out-Null
Expand-Archive -LiteralPath $Archive -DestinationPath $program
function Test-PortableRide([string[]]$options,[string]$marker) {
    $run=Start-Process -FilePath (Join-Path $program 'CyclingSimulator.exe') -WorkingDirectory $program -WindowStyle Hidden -ArgumentList $options -Wait -PassThru
    if ($run.ExitCode -ne 0 -or !(Test-Path -LiteralPath (Join-Path $profilePath $marker))) {
        throw "Failed $marker, exit code $($run.ExitCode). Files in $root"
    }
    Write-Output "Passed $marker"
}
try {
    $env:CYCLINGSIMULATOR_DATA_DIR=$profilePath
    Test-PortableRide @('--headless','--quit-after','420','--','--ride-smoke') 'ready-to-interrupt'
    Test-PortableRide @('--headless','--quit-after','1200','--','--ride-smoke','--recover') 'ride-finished'
    Test-PortableRide @('--headless','--quit-after','1800','--','--training-smoke') 'training-finished'
    Write-Output "Verified in $root"
} finally { $env:CYCLINGSIMULATOR_DATA_DIR=$previous }
