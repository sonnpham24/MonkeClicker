#ifndef AppVersion
  #error "AppVersion must be passed via /DAppVersion=..."
#endif
#ifndef PublishDir
  #error "PublishDir must be passed via /DPublishDir=..."
#endif
#ifndef OutputDir
  #error "OutputDir must be passed via /DOutputDir=..."
#endif
#ifndef OutputBaseFilename
  #error "OutputBaseFilename must be passed via /DOutputBaseFilename=..."
#endif
#ifndef RepoRoot
  #error "RepoRoot must be passed via /DRepoRoot=..."
#endif

[Setup]
AppId={{8E6D7A4C-5B92-4F1E-9C3A-2D84E7B610A1}
AppName=MonkeClicker
AppVersion={#AppVersion}
AppVerName=MonkeClicker {#AppVersion}
VersionInfoVersion={#AppVersion}.0
AppPublisher=sonnpham24
AppPublisherURL=https://github.com/sonnpham24/MonkeClicker
AppSupportURL=https://github.com/sonnpham24/MonkeClicker
DefaultDirName={autopf}\MonkeClicker
DefaultGroupName=MonkeClicker
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputDir}
OutputBaseFilename={#OutputBaseFilename}
SetupIconFile={#RepoRoot}\src\AutoClick.App\Assets\monke-icon.ico
UninstallDisplayIcon={app}\MonkeClicker.exe
UninstallDisplayName=MonkeClicker
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\MonkeClicker"; Filename: "{app}\MonkeClicker.exe"
Name: "{autodesktop}\MonkeClicker"; Filename: "{app}\MonkeClicker.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\MonkeClicker.exe"; Description: "{cm:LaunchProgram,MonkeClicker}"; Flags: nowait postinstall skipifsilent

