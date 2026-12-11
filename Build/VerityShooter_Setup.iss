#define MyAppName "Verity Shooter"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Hero3959"
#define MyAppExeName "VerityShooter.exe"
#define MyAppIcon "VerityShooter.ico"
#define SourceDir "VerityShooter_InstallData"

[Setup]
AppId={{A7E4C2B1-9F3D-4E8A-B5C6-D8F1E2A3B4C5}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL=https://github.com/Hero3959
AppSupportURL=https://github.com/Hero3959
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
LicenseFile=README.txt
OutputDir=.
OutputBaseFilename=VerityShooter_Setup
SetupIconFile={#MyAppIcon}
UninstallDisplayIcon={app}\{#MyAppIcon}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=admin
MinVersion=10.0

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#MyAppIcon}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppIcon}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppIcon}"; Tasks: desktopicon
Name: "{commonappdata}\Microsoft\Windows\Start Menu\Programs\{#MyAppName}.lnk"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppIcon}"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
procedure OpenGitHubLink(Sender: TObject);
var
  ResultCode: Integer;
begin
  ShellExec('open', 'https://github.com/Hero3959', '', '', SW_SHOWNORMAL, ewNoWait, ResultCode);
end;

procedure InitializeWizard;
var
  GitHubButton: TButton;
begin
  GitHubButton := TButton.Create(WizardForm);
  GitHubButton.Parent := WizardForm;
  GitHubButton.Caption := 'GitHub: Hero3959';
  GitHubButton.Width := 140;
  GitHubButton.Left := WizardForm.ClientWidth - GitHubButton.Width - 20;
  GitHubButton.Top := WizardForm.ClientHeight - 50;
  GitHubButton.OnClick := @OpenGitHubLink;
end;

[UninstallDelete]
Type: filesandordirs; Name: "{app}\VerityShooter_Data"
