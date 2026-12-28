#define AppName "Tesselware CrashDigest"
#ifndef AppVersion
  #define AppVersion "0.2.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\release\publish\CrashDigest-0.2.0-win-x64"
#endif

[Setup]
AppId={{B1E7C3A8-3D86-4F86-9F3F-2B7E2B7D0F10}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Tesselware Labs
AppPublisherURL=https://github.com/tesselware
DefaultDirName={autopf}\Tesselware\CrashDigest
DefaultGroupName=Tesselware CrashDigest
OutputBaseFilename=CrashDigest-{#AppVersion}-setup
OutputDir=..\release\installer
ArchitecturesInstallIn64BitMode=x64
ArchitecturesAllowed=x64compatible
PrivilegesRequired=lowest
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName={#AppName}

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\CrashDigest"; Filename: "{app}\Tesselware.CrashDigest.exe"
Name: "{autodesktop}\CrashDigest"; Filename: "{app}\Tesselware.CrashDigest.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Создать ярлык на рабочем столе"; GroupDescription: "Дополнительные ярлыки:"

[Run]
Filename: "{app}\Tesselware.CrashDigest.exe"; Description: "Запустить CrashDigest"; Flags: nowait postinstall skipifsilent


