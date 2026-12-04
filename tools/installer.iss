#if PREPROCVER != EncodeVer(6,7,3,0)
  #error Inno Setup 6.7.3 required
#endif
#ifndef StageDir
  #error StageDir required
#endif
[Setup]
AppId={{077D0A9B-3C55-4A90-9604-C0F2AE60ECCE}
AppName=CyclingSimulator
AppVersion=0.0.1
VersionInfoVersion=0.0.1.0
DefaultDirName={autopf}\CyclingSimulator
DefaultGroupName=CyclingSimulator
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.22000
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=commandline
OutputDir=..\artifacts
OutputBaseFilename=CyclingSimulator-lot0-win-x64
Compression=lzma2/fast
SolidCompression=yes
UninstallDisplayIcon={app}\CyclingSimulator.exe
DisableProgramGroupPage=yes

[Files]
Source: "{#StageDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\CyclingSimulator"; Filename: "{app}\CyclingSimulator.exe"
Name: "{group}\Diagnostic capteurs"; Filename: "{app}\tools\BleProbe\BleProbe.exe"
Name: "{group}\Diagnostic Tredict"; Filename: "{app}\tools\TredictProbe\TredictProbe.exe"
