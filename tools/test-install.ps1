# Exercises only a new temporary, current-user installation.
[CmdletBinding()]
param([string]$PreviousInstaller)
$ErrorActionPreference = 'Stop'
$appKey = 'Microsoft\Windows\CurrentVersion\Uninstall\{077D0A9B-3C55-4A90-9604-C0F2AE60ECCE}_is1'
foreach ($base in @('HKCU:\Software','HKLM:\Software','HKCU:\Software\WOW6432Node','HKLM:\Software\WOW6432Node')) {
    if (Test-Path -LiteralPath (Join-Path $base $appKey)) { throw 'Existing installation, test stopped.' }
}
$parentDir = [IO.Path]::GetFullPath((Join-Path (Split-Path $PSScriptRoot -Parent) 'artifacts'))
$targetDir = Join-Path $parentDir ('install-smoke-' + [guid]::NewGuid().ToString('N'))
if ((Test-Path -LiteralPath $targetDir) -or [IO.Path]::GetDirectoryName($targetDir) -ne $parentDir) { throw 'Invalid temporary path.' }
$checkDir = Join-Path $env:LOCALAPPDATA 'CyclingSimulator\logs'
$desktopShortcut = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'CyclingSimulator.lnk'
if (Test-Path -LiteralPath $desktopShortcut) { throw 'Existing desktop shortcut, isolated install test stopped.' }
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
$flags = @('/SP-','/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/CURRENTUSER',('/DIR="' + $targetDir + '"'))
$installer = Join-Path $parentDir 'CyclingSimulator-1.6.0-win-x64.exe'
$app = Join-Path $targetDir 'CyclingSimulator.exe'
$upgradeData = $null
if ($PreviousInstaller) {
    Invoke-Smoke (Resolve-Path -LiteralPath $PreviousInstaller).Path $flags
    Verify-Witnesses
    $previousVersion = (Get-Item -LiteralPath $PreviousInstaller).VersionInfo.ProductVersion.Trim()
    if ($previousVersion -in @('0.1.0','0.2.0','0.2.1','0.3.0','0.3.1','0.3.2','0.3.3','0.3.4','0.4.0','0.4.1','0.5.0','0.5.1','0.8.0','0.9.0','1.0.0','1.4.0','1.5.0','1.6.0','1.6.1','1.7.0','1.7.1','1.8.0')) {
        $upgradeData = Join-Path $parentDir ('migration-smoke-' + [guid]::NewGuid().ToString('N'))
        $null = New-Item -ItemType Directory -Path $upgradeData
        $null = New-Item -ItemType File -Path (Join-Path $upgradeData 'isolated-ui-test')
        $savedData = $env:CYCLINGSIMULATOR_DATA_DIR
        try {
            $env:CYCLINGSIMULATOR_DATA_DIR = $upgradeData
            Invoke-Smoke $app @('--headless','--quit-after','420','--','--ride-smoke')
            if (!(Test-Path -LiteralPath (Join-Path $upgradeData 'ready-to-interrupt'))) { throw 'Previous release did not record.' }
        } finally { $env:CYCLINGSIMULATOR_DATA_DIR = $savedData }
    }
}
Invoke-Smoke $installer $flags
Verify-Witnesses
if (!(Test-Path -LiteralPath $app)) { throw 'Application missing.' }
if (!(Test-Path -LiteralPath $desktopShortcut)) { throw 'Default desktop shortcut missing.' }
$launcher = (New-Object -ComObject WScript.Shell).CreateShortcut($desktopShortcut)
$icon = Join-Path $targetDir 'CyclingSimulator.ico'
if ($launcher.TargetPath -ne $app -or $launcher.WorkingDirectory -ne $targetDir -or
    ($launcher.IconLocation -replace ',\s*0$','') -ne $icon -or !(Test-Path -LiteralPath $icon)) {
    throw 'Desktop shortcut target, working directory or icon invalid.'
}
if ($upgradeData) {
    $savedData = $env:CYCLINGSIMULATOR_DATA_DIR
    try {
        $env:CYCLINGSIMULATOR_DATA_DIR = $upgradeData
        Invoke-Smoke $app @('--headless','--quit-after','1500','--','--ride-smoke','--recover')
        if (!(Test-Path -LiteralPath (Join-Path $upgradeData 'ride-finished'))) { throw 'Previous activity recovery failed.' }
        $backupFilter = if ($previousVersion -eq '0.1.0') { 'activities-before-v2-*.sqlite3' }
            elseif ($previousVersion -in @('0.2.0','0.2.1')) { 'activities-before-v3-*.sqlite3' }
            elseif ($previousVersion -in @('0.9.0','1.0.0','1.4.0','1.5.0','1.6.0','1.6.1','1.7.0','1.7.1','1.8.0')) { 'activities-before-v5-*.sqlite3' }
            else { 'activities-before-v4-*.sqlite3' }
        $backup = @(Get-ChildItem -LiteralPath $upgradeData -File -Filter $backupFilter)
        if ($previousVersion -in @('1.5.0','1.6.0','1.6.1','1.7.0','1.7.1','1.8.0')) {
            if ($backup.Count -ne 0) { throw 'Unexpected migration of schema v5.' }
        } else {
            if ($backup.Count -ne 1) { throw 'Missing migration backup.' }
            $witnesses += Get-FileHash -LiteralPath $backup[0].FullName
        }
        $witnesses += Get-FileHash -LiteralPath (Join-Path $upgradeData 'activities.sqlite3')
        Write-Output 'Previous installed ride recovered and completed after migration.'
    } finally { $env:CYCLINGSIMULATOR_DATA_DIR = $savedData }
}
$start = Get-Date
Invoke-Smoke $app @('--headless','--quit-after','180','--','--bench')
$smokeFile = Get-ChildItem -LiteralPath $checkDir -File | Where-Object LastWriteTime -ge $start | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (!$smokeFile -or !(Select-String -LiteralPath $smokeFile.FullName -SimpleMatch 'BENCH_SAMPLE virtual' -Quiet)) { throw 'Installed virtual sensors did not start.' }
$witnesses += Get-FileHash -LiteralPath $smokeFile.FullName
# Exercise the installed Start menu command without an executable override, from outside the install directory.
$shortcutInfo = Get-ItemProperty -LiteralPath (Join-Path 'HKCU:\Software' $appKey)
$group = $shortcutInfo.'Inno Setup: Icon Group'
foreach ($required in 'GUIDE-1.5.md','GUIDE-1.4.md','GUIDE-1.0.md','GUIDE-0.9.md','GUIDE-0.8.md','NUIT.md','CYCLISTE.md','apercus\cycliste-0.5.1.jpg') {
    if (!(Test-Path -LiteralPath (Join-Path $targetDir $required))) { throw "Missing $required" }
}
$ultraPath=Join-Path ([Environment]::GetFolderPath('Programs')) "$group\CyclingSimulator Ultra.lnk"
if (!(Test-Path -LiteralPath $ultraPath)) {throw 'Missing Ultra shortcut'}
$ultra=(New-Object -ComObject WScript.Shell).CreateShortcut($ultraPath)
if ($ultra.TargetPath -ne $app -or $ultra.Arguments -ne '--rendering-method forward_plus') {throw 'Incorrect Ultra shortcut'}
if (!$group -or [IO.Path]::GetFullPath($shortcutInfo.InstallLocation).TrimEnd('\') -ne $targetDir) { throw 'Unexpected shortcut registration.' }
$linkPath = Join-Path ([Environment]::GetFolderPath('Programs')) "$group\Comparer les moteurs de rendu.lnk"
if (!(Test-Path -LiteralPath $linkPath)) { throw 'Renderer shortcut missing.' }
$link = (New-Object -ComObject WScript.Shell).CreateShortcut($linkPath)
$rendererStart = Get-Date
# Drop only the interactive keep-open flag so the unattended process can finish.
$benchArgs = ($link.Arguments -replace '(?i)\s-NoExit\b','') + ' -Development -Smoke -Passes 1'
Invoke-Smoke $link.TargetPath @($benchArgs)
$reports = @(Get-ChildItem -LiteralPath $checkDir -Filter 'rendu-*.json' -File | Where-Object LastWriteTime -ge $rendererStart)
if ($reports.Count -ne 1) { throw 'Missing or ambiguous renderer smoke report.' }
$measurements = (Get-Content -LiteralPath $reports[0].FullName -Raw -Encoding UTF8 | ConvertFrom-Json).runs
if (($measurements.renderer -join ',') -ne 'mobile,forward_plus') { throw 'Both renderer passes must finish.' }
Write-Output 'Installed PowerShell shortcut resolved both renderers without -Executable.'
& (Join-Path $targetDir 'tools\BleProbe\BleProbe.exe') --radio
if ($LASTEXITCODE) { throw 'Installed BLE probe failed.' }
$rideData = Join-Path $parentDir ('ride-smoke-' + [guid]::NewGuid().ToString('N'))
$oldData = $env:CYCLINGSIMULATOR_DATA_DIR
try {
    $env:CYCLINGSIMULATOR_DATA_DIR = $rideData
    $null = New-Item -ItemType Directory -Path $rideData
    $null = New-Item -ItemType File -Path (Join-Path $rideData 'isolated-ui-test')
    $rideArgs = @('--headless','--quit-after','1500','--','--ride-smoke')
    $process = Start-Process -FilePath $app -ArgumentList $rideArgs -WindowStyle Hidden -PassThru
    try {
        $wait = [Diagnostics.Stopwatch]::StartNew()
        $marker = Join-Path $rideData 'ready-to-interrupt'
        while (!(Test-Path -LiteralPath $marker) -and !$process.HasExited -and $wait.Elapsed.TotalSeconds -lt 25) {
            Start-Sleep -Milliseconds 100
        }
        if (!(Test-Path -LiteralPath $marker)) { throw "Ride screen failed before interruption ($($process.ExitCode))." }
    } finally {
        if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() }
        $process.Dispose()
    }
    Invoke-Smoke $installer $flags
    Invoke-Smoke $app ($rideArgs + @('--recover'))
    if (!(Test-Path -LiteralPath (Join-Path $rideData 'ride-finished'))) { throw 'Ride recovery did not finish.' }
    Invoke-Smoke $app @('--headless','--quit-after','1800','--','--ble-scan-smoke')
    if (!(Test-Path -LiteralPath (Join-Path $rideData 'scan-finished'))) { throw 'Installed Bluetooth discovery failed.' }
    Invoke-Smoke $app @('--headless','--quit-after','1800','--','--training-smoke')
    if (!(Test-Path -LiteralPath (Join-Path $rideData 'training-finished'))) { throw 'Installed workout and offline queue failed.' }
    Write-Output 'Installed workout, intensity control, camera switch and offline transfer queue passed.'
    Write-Output ("BLE devices discovered from the installed ride screen: " + (Get-Content -LiteralPath (Join-Path $rideData 'scan-finished')))
    $witnesses += Get-FileHash -LiteralPath (Join-Path $rideData 'activities.sqlite3')
} finally { $env:CYCLINGSIMULATOR_DATA_DIR = $oldData }
Verify-Witnesses
$registration = Get-ItemProperty -LiteralPath (Join-Path 'HKCU:\Software' $appKey)
if ([IO.Path]::GetFullPath($registration.InstallLocation).TrimEnd('\') -ne $targetDir) { throw 'Unexpected uninstall target.' }
Invoke-Smoke (Join-Path $targetDir 'unins000.exe') @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART')
Verify-Witnesses
if (Test-Path -LiteralPath $app) { throw 'Temporary binary was not uninstalled.' }
if (Test-Path -LiteralPath $desktopShortcut) { throw 'Desktop shortcut was not uninstalled.' }
"Install, launch, reinstall, uninstall passed. Preserved logs (SHA-256): $($witnesses.Count)."
