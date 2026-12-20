[Setup]
AppId=Daylist.Desktop
AppName=Daylist
AppVersion=2.1.0
AppPublisher=Daylist
DefaultDirName={localappdata}\Daylist\Application
DefaultGroupName=Daylist
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
OutputDir=dist
OutputBaseFilename=Daylist-Setup-2.1.0-x64
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
UninstallDisplayIcon={app}\Daylist.exe
CloseApplications=yes
RestartApplications=no
[Tasks]
Name: "startup"; Description: "Launch Daylist when I sign in"; GroupDescription: "Windows sign-in:"
[Files]
Source: "bin\Release\net48\Daylist.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "bin\Release\net48\Daylist.exe.config"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist
[Icons]
Name: "{autoprograms}\Daylist"; Filename: "{app}\Daylist.exe"
Name: "{userstartup}\Daylist"; Filename: "{app}\Daylist.exe"; Tasks: startup
[Run]
Filename: "{app}\Daylist.exe"; Description: "Launch Daylist"; Flags: postinstall nowait skipifsilent
