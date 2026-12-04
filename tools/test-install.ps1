# Exercises only a new temporary, current-user installation.
$ErrorActionPreference = 'Stop'
$appKey = 'Microsoft\Windows\CurrentVersion\Uninstall\{077D0A9B-3C55-4A90-9604-C0F2AE60ECCE}_is1'
foreach ($base in @('HKCU:\Software','HKLM:\Software','HKCU:\Software\WOW6432Node','HKLM:\Software\WOW6432Node')) {
    if (Test-Path -LiteralPath (Join-Path $base $appKey)) { throw 'Existing installation, test stopped.' }
}
$parentDir = [IO.Path]::GetFullPath((Join-Path (Split-Path $PSScriptRoot -Parent) 'artifacts'))
$targetDir = Join-Path $parentDir ('install-smoke-' + [guid]::NewGuid().ToString('N'))
if ((Test-Path -LiteralPath $targetDir) -or [IO.Path]::GetDirectoryName($targetDir) -ne $parentDir) { throw 'Invalid temporary path.' }
$checkDir = Join-Path $env:LOCALAPPDATA 'CyclingSimulator\logs'
$witnesses = @()
if (Test-Path $checkDir) { $witnesses = @(Get-ChildItem -LiteralPath $checkDir -File -Filter 'bench-*.log' | Get-FileHash) }
function Verify-Witnesses {
    foreach ($entry in $witnesses) {
        if ((Get-FileHash -LiteralPath $entry.Path).Hash -ne $entry.Hash) { throw 'Existing log changed.' }
    }
}
function Invoke-Smoke([string]$program, [string[]]$options) {
    $run = Start-Process -FilePath $program -ArgumentList $options -WindowStyle Hidden -Wait -PassThru
    if ($run.ExitCode -ne 0) { throw "Smoke test failed ($($run.ExitCode))." }
}
$flags = @('/SP-','/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/CURRENTUSER','/NOICONS',('/DIR="' + $targetDir + '"'))
$installer = Join-Path $parentDir 'CyclingSimulator-lot0-win-x64.exe'
Invoke-Smoke $installer $flags
Verify-Witnesses
$app = Join-Path $targetDir 'CyclingSimulator.exe'
if (!(Test-Path -LiteralPath $app)) { throw 'Application missing.' }
$start = Get-Date
Invoke-Smoke $app @('--headless','--quit-after','180')
$smokeFile = Get-ChildItem -LiteralPath $checkDir -File | Where-Object LastWriteTime -ge $start | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (!$smokeFile -or !(Select-String -LiteralPath $smokeFile.FullName -SimpleMatch 'BENCH_SAMPLE virtual' -Quiet)) { throw 'Installed virtual sensors did not start.' }
$witnesses += Get-FileHash -LiteralPath $smokeFile.FullName
& (Join-Path $targetDir 'tools\BleProbe\BleProbe.exe') --radio
if ($LASTEXITCODE) { throw 'Installed BLE probe failed.' }
Invoke-Smoke $installer $flags
Verify-Witnesses
$registration = Get-ItemProperty -LiteralPath (Join-Path 'HKCU:\Software' $appKey)
if ([IO.Path]::GetFullPath($registration.InstallLocation).TrimEnd('\') -ne $targetDir) { throw 'Unexpected uninstall target.' }
Invoke-Smoke (Join-Path $targetDir 'unins000.exe') @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART')
Verify-Witnesses
if (Test-Path -LiteralPath $app) { throw 'Temporary binary was not uninstalled.' }
"Install, launch, reinstall, uninstall passed. Preserved logs (SHA-256): $($witnesses.Count)."
