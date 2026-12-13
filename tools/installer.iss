#if PREPROCVER != EncodeVer(6,7,3,0)
  #error Inno Setup 6.7.3 required
#endif
#ifndef StageDir
  #error StageDir required
#endif
[Setup]
AppId={{077D0A9B-3C55-4A90-9604-C0F2AE60ECCE}
AppName=CyclingSimulator
AppVersion=1.5.0
VersionInfoVersion=1.5.0.0
DefaultDirName={autopf}\CyclingSimulator
DefaultGroupName=CyclingSimulator
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.22000
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=commandline
OutputDir=..\artifacts
OutputBaseFilename=CyclingSimulator-1.5.0-win-x64
Compression=lzma2/fast
SolidCompression=yes
SetupIconFile={#StageDir}\CyclingSimulator.ico
UninstallDisplayIcon={app}\CyclingSimulator.ico
DisableProgramGroupPage=yes

[Files]
Source: "{#StageDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Tasks]
Name: "desktopicon"; Description: "Créer un raccourci sur le Bureau"

[Icons]
Name: "{group}\CyclingSimulator Ultra"; Filename: "{app}\CyclingSimulator.exe"; Parameters: "--rendering-method forward_plus"; WorkingDir: "{app}"; IconFilename: "{app}\CyclingSimulator.ico"
Name: "{group}\CyclingSimulator"; Filename: "{app}\CyclingSimulator.exe"; IconFilename: "{app}\CyclingSimulator.ico"
Name: "{autodesktop}\CyclingSimulator"; Filename: "{app}\CyclingSimulator.exe"; WorkingDir: "{app}"; IconFilename: "{app}\CyclingSimulator.ico"; Tasks: desktopicon
Name: "{group}\Diagnostic capteurs"; Filename: "{app}\tools\BleProbe\BleProbe.exe"
Name: "{group}\Comparer les moteurs de rendu"; Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -NoExit -ExecutionPolicy Bypass -File ""{app}\compare-renderers.ps1"""
Name: "{group}\Diagnostic coupure Tacx"; Filename: "{cmd}"; Parameters: "/D /K """"{app}\tools\BleProbe\BleProbe.exe"" --link-loss"""
Name: "{group}\Diagnostic Tredict"; Filename: "{cmd}"; Parameters: "/D /K """"{app}\tools\TredictProbe\TredictProbe.exe"""" "
