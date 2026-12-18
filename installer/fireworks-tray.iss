; Inno Setup script for fireworks-tray — per-user install, no admin required.
; Built by .github/workflows/release.yml with:
;   ISCC.exe /DAppVersion=x.y.z /DPublishDir=<abs path to publish\win-x64> fireworks-tray.iss

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef PublishDir
  #define PublishDir "..\publish\win-x64"
#endif

[Setup]
AppId={{CC52CF4B-78AB-4A20-838A-59B82A94135F}
AppName=fireworks-tray
AppVersion={#AppVersion}
AppPublisher=awkto
AppPublisherURL=https://github.com/awkto/fireworks-tray
DefaultDirName={localappdata}\Programs\fireworks-tray
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=lowest
OutputDir=Output
OutputBaseFilename=fireworks-tray-setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes
UninstallDisplayIcon={app}\fireworks-tray.exe
WizardStyle=modern

[Tasks]
Name: "startup"; Description: "Start fireworks-tray when you sign in to Windows"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{userprograms}\fireworks-tray"; Filename: "{app}\fireworks-tray.exe"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; \
  ValueName: "fireworks-tray"; ValueData: """{app}\fireworks-tray.exe"""; Tasks: startup; \
  Flags: uninsdeletevalue

[Run]
Filename: "{app}\fireworks-tray.exe"; Description: "Launch fireworks-tray"; \
  Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{cmd}"; Parameters: "/C taskkill /im fireworks-tray.exe /f"; \
  Flags: runhidden; RunOnceId: "KillTray"
