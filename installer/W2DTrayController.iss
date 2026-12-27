; Window2Desktop Tray Controller – Inno-Setup-Skript (aufgebaut wie beim AV Tray Controller)
; Bauen: build.bat (lokal) oder GitHub Actions. Version von außen: ISCC /DAppVersion=1.2.3

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#define AppName "Window2Desktop Tray Controller"
#define AppExe "W2DTrayController.exe"
#define RunValue "W2DTrayController"

[Setup]
AppId={{302BB558-B5A5-428B-B2FC-7ABAE3218325}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Andreas Stegmann
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
; Installation pro Benutzer ohne Admin-Rechte (auf Wunsch für alle Benutzer)
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=..\dist
OutputBaseFilename=W2DTrayController-Setup-{#AppVersion}
SetupIconFile=..\assets\app.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
LicenseFile=..\LICENSE
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=force
RestartApplications=no
LanguageDetectionMethod=uilanguage
ShowLanguageDialog=no

[Languages]
; Sprache wie die Windows-Oberfläche: Deutsch bei deutschem Windows, sonst Englisch (erste Sprache = Rückfall)
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[Tasks]
; „Mit Windows starten“ setzt das Programm beim ersten Start selbst (abschaltbar in den Einstellungen)
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\dist\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; Beim Deinstallieren: Autostart-Eintrag und Einstellungen entfernen
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "{#RunValue}"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\W2DTrayController"; ValueType: none; Flags: uninsdeletekey

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{cmd}"; Parameters: "/c taskkill /im {#AppExe} /f"; Flags: runhidden; RunOnceId: "StopApp"
