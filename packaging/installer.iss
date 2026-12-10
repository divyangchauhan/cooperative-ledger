#ifndef AppVersion
  #error AppVersion is required
#endif
#ifndef PublishRoot
  #error PublishRoot is required
#endif
#ifndef ArtifactDirectory
  #error ArtifactDirectory is required
#endif

[Setup]
AppId={{AC9F54E0-2E2D-49C0-9915-DF72F91B6DA4}
AppName=Cooperative Ledger
AppVersion={#AppVersion}
AppPublisher=Divyang Chauhan
AppSupportURL=https://github.com/divyangchauhan/cooperative-ledger/issues
DefaultDirName={localappdata}\Programs\CooperativeLedger
DefaultGroupName=Cooperative Ledger
PrivilegesRequired=lowest
ArchitecturesAllowed=x86 x64
MinVersion=10.0.19044
OutputDir={#ArtifactDirectory}
OutputBaseFilename=CooperativeLedger-{#AppVersion}-Setup
SetupIconFile=..\src\CooperativeLedger.Desktop\Assets\App.ico
UninstallDisplayIcon={app}\CooperativeLedger.Desktop.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
DisableProgramGroupPage=yes
DisableWelcomePage=no
VersionInfoVersion={#AppVersion}.0
VersionInfoProductName=Cooperative Ledger
VersionInfoDescription=Cooperative Ledger Setup

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Files]
Source: "{#PublishRoot}\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Check: IsWin64
Source: "{#PublishRoot}\win-x86\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Check: not IsWin64

[Icons]
Name: "{group}\Cooperative Ledger"; Filename: "{app}\CooperativeLedger.Desktop.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Cooperative Ledger"; Filename: "{app}\CooperativeLedger.Desktop.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\CooperativeLedger.Desktop.exe"; Description: "Open Cooperative Ledger"; Flags: nowait postinstall skipifsilent

; Ledger folders and remembered locations are user data. Do not delete them on uninstall.
