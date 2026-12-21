[Setup]
AppId=AIQuotaMonitorPreview
AppName=AI Quota Monitor Preview
AppVersion=1.0.0-beta.3-experimental.1
AppPublisher=Vladimir Stanković
AppPublisherURL=https://github.com/vladimirstankovic/AI-Quota-Monitor
VersionInfoVersion=1.0.0.3
DefaultDirName={localappdata}\Programs\AIQuotaMonitorPreview
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\AIQuotaMonitor.exe
SetupIconFile=..\src\clock.ico
OutputDir=..\dist
OutputBaseFilename=AI-Quota-Monitor-1.0.0-beta.3-experimental.1-setup-x64
Compression=lzma2
SolidCompression=yes
AppMutex=Local\AIQuotaMonitorAlpha1
[Tasks]
Name: desktop; Description: "Create a desktop shortcut"; Flags: unchecked
Name: startup; Description: "Start at sign-in"
[Files]
Source: "..\build\portable\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\portable\PRIVACY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\portable\AIQuotaMonitor.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\portable\clock.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\portable\START.txt"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\AI Quota Monitor Preview"; Filename: "{app}\AIQuotaMonitor.exe"
Name: "{userdesktop}\AI Quota Monitor Preview"; Filename: "{app}\AIQuotaMonitor.exe"; Tasks: desktop
Name: "{userstartup}\AI Quota Monitor Preview"; Filename: "{app}\AIQuotaMonitor.exe"; Parameters: "--login"; Tasks: startup
[Run]
Filename: "{app}\AIQuotaMonitor.exe"; Description: "Open AI Quota Monitor"; Flags: nowait postinstall skipifsilent
