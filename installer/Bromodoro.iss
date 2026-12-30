; Builds BromodoroSetup.exe. Run build-installer.ps1 instead of compiling this directly.
#ifndef Version
  #define Version "0.0.0"
#endif

[Setup]
AppId={{6E0B1D0C-5B0E-4B7B-9C57-2F6B2B7F0C41}
AppName=Bromodoro
AppVersion={#Version}
AppVerName=Bromodoro {#Version}
VersionInfoVersion={#Version}
AppCopyright=Copyright (c) 2026 Victor Nguyen
LicenseFile=..\LICENSE
; Only for the current user, so Windows never asks for an administrator.
PrivilegesRequired=lowest
DefaultDirName={autopf}\Bromodoro
DisableProgramGroupPage=yes
DisableDirPage=yes
DisableReadyPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputBaseFilename=BromodoroSetup
SetupIconFile=..\src\Bromodoro\Bromodoro.ico
UninstallDisplayIcon={app}\Bromodoro.exe
WizardStyle=modern
; The exe is already compressed.
Compression=lzma2/fast
CloseApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "ja"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "ko"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "zh"; MessagesFile: "ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"
Name: "startup"; Description: "{cm:AutoStartProgram,Bromodoro}"

[Files]
Source: "{#Source}\Bromodoro.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Bromodoro"; Filename: "{app}\Bromodoro.exe"
Name: "{autodesktop}\Bromodoro"; Filename: "{app}\Bromodoro.exe"; Tasks: desktopicon

[Registry]
; The same entry the At sign-in switch in the app turns on and off.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Bromodoro"; ValueData: """{app}\Bromodoro.exe"""; Tasks: startup
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Bromodoro"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\Bromodoro.exe"; Description: "{cm:LaunchProgram,Bromodoro}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{app}\Bromodoro.exe"; Parameters: "--quit"; RunOnceId: "Quit"

[Code]
{ An update cannot replace the exe while it runs, so ask the old one to save and close. }
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  if FileExists(ExpandConstant('{app}\Bromodoro.exe')) then
    Exec(ExpandConstant('{app}\Bromodoro.exe'), '--quit', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Result := '';
end;
