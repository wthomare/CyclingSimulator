[CmdletBinding()]
param([switch]$Package, [string]$Godot, [string]$Iscc)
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
    if (!$Package) { return }
    if (!$Godot) {
        $Godot = Join-Path $env:LOCALAPPDATA 'CyclingSimulator-Dev\godot-4.7.2\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
    }
    if (!$Iscc) { $Iscc = Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe' }
    if ((& $Godot --version) -notlike '4.7.2.stable.mono.*') { throw 'Godot 4.7.2 stable .NET requis.' }
    if (!(Test-Path -LiteralPath $Iscc)) { throw 'ISCC.exe introuvable.' }

    $stage = Join-Path $root ('artifacts\stage-' + [Guid]::NewGuid().ToString('N'))
    [IO.Directory]::CreateDirectory($stage) | Out-Null
    Run $Godot @('--headless','--path','src/Game','--import')
    Run $Godot @('--headless','--path','src/Game','--quit-after','100')
    Run $Godot @('--headless','--path','src/Game','--export-release','Windows Desktop',"$stage\CyclingSimulator.exe")
    foreach ($probe in @('BleProbe','TredictProbe')) {
        Run dotnet @('publish',"tools/$probe/$probe.csproj",'-c','Release','-r','win-x64','--self-contained','true','-o',"$stage\tools\$probe")
    }
    Copy-Item -LiteralPath 'docs/LOT_0_VALIDATION.md' -Destination "$stage\VALIDATION.md"
    Run $Iscc @('/Q',"/DStageDir=$stage",'tools/installer.iss')
    Write-Output "Export autonome : $stage"
    Get-FileHash 'artifacts/CyclingSimulator-lot0-win-x64.exe'
} finally { Pop-Location }
