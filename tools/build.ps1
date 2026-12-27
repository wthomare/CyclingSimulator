[CmdletBinding()]
param([switch]$Package, [switch]$Portable, [string]$Godot, [string]$Iscc)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    $sdk = (Get-Content global.json -Raw | ConvertFrom-Json).sdk.version
    $localSdk = Join-Path $env:LOCALAPPDATA "CyclingSimulator-Dev\sdk-$sdk"
    if (Test-Path "$localSdk\dotnet.exe") {
        $env:DOTNET_ROOT = $localSdk
        $env:Path = "$localSdk;$env:Path"
    }
    function Run([string]$exe, [string[]]$arguments) {
        & $exe @arguments
        if ($LASTEXITCODE -ne 0) { throw "$exe a échoué ($LASTEXITCODE)." }
    }
    Run dotnet @('restore','CyclingSimulator.slnx','--locked-mode')
    Run dotnet @('build','CyclingSimulator.slnx','--no-restore')
    Run dotnet @('test','CyclingSimulator.slnx','--no-build')
    if (!$Package -and !$Portable) { return }
    if (!$Godot) {
        $Godot = Join-Path $env:LOCALAPPDATA 'CyclingSimulator-Dev\godot-4.7.2\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
    }
    if (!$Iscc) { $Iscc = Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe' }
    if ((& $Godot --version) -notlike '4.7.2.stable.mono.*') { throw 'Godot 4.7.2 stable .NET requis.' }
    if ($Package -and !(Test-Path -LiteralPath $Iscc)) { throw 'ISCC.exe introuvable.' }

    $stage = Join-Path $root ('artifacts\stage-' + [Guid]::NewGuid().ToString('N'))
    [IO.Directory]::CreateDirectory($stage) | Out-Null
    # Godot 4.7.2 can exit with 0xC0000005 during the first cold asset import.
    # Only retry this idempotent step. Propagate every test and export failure.
    $importArgs = @('--headless','--path','src/Game','--import')
    & $Godot @importArgs
    $importResult = $LASTEXITCODE
    if ($importResult -eq -1073741819) {
        Write-Warning 'Godot a interrompu le premier import (0xC0000005). Nouvelle tentative avec journal détaillé.'
        Run $Godot ($importArgs + '--verbose')
    } elseif ($importResult -ne 0) {
        throw "Import Godot en échec ($importResult)."
    }
    foreach ($assetTest in @('tools/art/rider/verify_grip_axes.gd','tools/art/rider/verify_anatomy.gd','tools/art/rider/verify_joint_axes.gd','tools/art/rider/verify_jolt.gd','tools/art/rider/verify_rider.gd','tools/art/rider/verify_avatar16.gd','tools/art/rider/verify_drink.gd','tools/art/rider/verify_contacts.gd','tools/art/rider/verify_sway.gd','tools/art/bike/verify-bike.gd')) {
        Run $Godot @('--headless','--path','src/Game','--script',(Resolve-Path $assetTest).Path)
    }
    Run $Godot @('--headless','--path','src/Game','--quit-after','100','--','--bench')
    Run $Godot @('--headless','--path','src/Game','--export-release','Windows Desktop',"$stage\CyclingSimulator.exe")
    foreach ($probe in @('BleProbe','TredictProbe')) {
        Run dotnet @('publish',"tools/$probe/$probe.csproj",'-c','Release','-r','win-x64','--self-contained','true','-o',"$stage\tools\$probe")
    }
    Copy-Item -LiteralPath 'docs/LOT_0_VALIDATION.md' -Destination "$stage\VALIDATION.md"
    Copy-Item -LiteralPath 'docs/LOT_1.md' -Destination "$stage\SORTIE-SIMULEE.md"
    Copy-Item -LiteralPath 'docs/VERSION_0_3.md' -Destination "$stage\ENTRAINEMENT.md"
    Copy-Item -LiteralPath 'docs/VERSION_0_4.md' -Destination "$stage\PARCOURS.md"
    Copy-Item -LiteralPath 'docs/VERSION_0_4_1.md' -Destination "$stage\VALLEES.md"
    Copy-Item -LiteralPath 'docs/VERSION_0_5.md' -Destination "$stage\NUIT.md"
    Copy-Item -LiteralPath 'docs/VERSION_0_5_1.md' -Destination "$stage\CYCLISTE.md"
    Copy-Item -LiteralPath 'docs/VERSION_0_8.md' -Destination "$stage\GUIDE-0.8.md"
    Copy-Item -LiteralPath 'docs/VERSION_0_9.md' -Destination "$stage\GUIDE-0.9.md"
    Copy-Item -LiteralPath 'docs/VERSION_1_0.md' -Destination "$stage\GUIDE-1.0.md"
    Copy-Item -LiteralPath 'docs/VERSION_1_4.md' -Destination "$stage\GUIDE-1.4.md"
    Copy-Item -LiteralPath 'docs/VERSION_1_5.md' -Destination "$stage\GUIDE-1.5.md"
    foreach ($guide in 'VERSION_1_6_1','VALIDATION_1_6_1','AUDIT_ARCHITECTURE_1_6','CIRCUITS_URBAINS','GALERIES','VIE_URBAINE','CANOPEE','VALIDATION_1_6','PAYSAGES','EFFORT','MATIERES','LUMIERES','QUARTIERS','TERRASSES','DANSEUSE','CRISTAL','DEMARRAGE','ARCHITECTURE','PLUIE','NEOPOLIS','CHAUSSEE','CORPS','BRAS','JOLT','VERSION_1_6','BIOMECANIQUE','DECORS_16','AVATAR_16','PHYSIQUE_16') {
        Copy-Item -LiteralPath "docs/$guide.md" -Destination $stage
    }
    Copy-Item -LiteralPath 'docs/apercus' -Destination "$stage\apercus" -Recurse
    Copy-Item -LiteralPath 'tools/compare-renderers.ps1' -Destination $stage
    Copy-Item -LiteralPath 'tools/CyclingSimulator.ico' -Destination $stage
    Copy-Item -LiteralPath 'tools/licenses' -Destination $stage -Recurse
    $packageCache = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget\packages' }
    Copy-Item -LiteralPath (Join-Path $packageCache 'garmin.fit.sdk\21.222.0\LICENSE.txt') -Destination "$stage\Garmin-FIT-LICENSE.txt"
    if ($Portable) {
        $zip = Join-Path $root 'artifacts\CyclingSimulator-1.6.1-portable-win-x64.zip'
        Compress-Archive -Path "$stage\*" -DestinationPath $zip -Force
        Get-FileHash $zip
        if (!$Package) { return }
    }
    Run $Iscc @('/Q',"/DStageDir=$stage",'tools/installer.iss')
    Write-Output "Export autonome : $stage"
    Get-FileHash 'artifacts/CyclingSimulator-1.6.1-win-x64.exe'
} finally { Pop-Location }
