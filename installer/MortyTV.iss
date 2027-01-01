#define Version "2.1.0"
[Setup]
AppId=MortysCode.MortyTV
AppName=MortyTV
AppVersion={#Version}
AppPublisher=MortysCode
AppPublisherURL=https://github.com/MortysCode/MortyTV
DefaultDirName={localappdata}\Programs\MortyTV
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
UninstallDisplayIcon={app}\MortyTV.exe
WizardStyle=modern
OutputDir=..\bin\release-installer
OutputBaseFilename=MortyTV-Setup-{#Version}-x64
Compression=lzma2/fast
SolidCompression=yes
SetupLogging=yes
CloseApplications=yes
RestartApplications=no
[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
[Files]
Source: "..\bin\release-payload\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.pdb,StealthSurf.apk"
[Icons]
Name: "{autoprograms}\MortyTV"; Filename: "{app}\MortyTV.exe"; Parameters: "--tv"
Name: "{autodesktop}\MortyTV"; Filename: "{app}\MortyTV.exe"; Parameters: "--tv"
[Run]
Filename: "{app}\MortyTV.exe"; Parameters: "--tv"; Description: "Открыть MortyTV"; Flags: postinstall nowait skipifsilent
