; build.ps1 ile derlenir; Stage, paketlenecek klasordur.
#ifndef Stage
  #error Once build.ps1 calistirilmali
#endif
#if FileExists(Stage + "\appsettings.Local.json")
  #error API anahtari pakete girmemeli
#endif

[Setup]
AppId={{8E2B6C41-5D0F-4C7E-9A57-3B1F0C6D2A94}
AppName=AlgoVision
AppVersion=1.0.0
AppVerName=AlgoVision 1.0.0
AppPublisher=AlgoVision
DefaultDirName={autopf}\AlgoVision
DefaultGroupName=AlgoVision
; Veritabani uygulama klasorunde durdugu icin yalnizca kullaniciya kurulur; yonetici izni gerekmez.
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
DisableWelcomePage=no
DisableDirPage=no
DisableProgramGroupPage=yes
WizardStyle=modern
Compression=lzma2/fast
SolidCompression=yes
LZMANumBlockThreads=4
OutputDir=Output
OutputBaseFilename=AlgoVision_Setup
UninstallDisplayName=AlgoVision
UninstallDisplayIcon={app}\AlgoVision.UI.exe

[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#Stage}\*"; DestDir: "{app}"; Excludes: "appsettings.Local.json,*.db"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\AlgoVision"; Filename: "{app}\AlgoVision.UI.exe"
Name: "{autodesktop}\AlgoVision"; Filename: "{app}\AlgoVision.UI.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\AlgoVision.UI.exe"; Description: "{cm:LaunchProgram,AlgoVision}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Python'un calisirken urettigi onbellek dosyalari. Kullanicinin veritabani (algovision.db) silinmez.
Type: filesandordirs; Name: "{app}\services"
