[Setup]
AppId=SouthernAlley.QuotaMini.Beta
AppName=Quota Mini Beta
AppPublisher=SouthernAlley
AppVersion=0.3.0-beta.3
VersionInfoVersion=0.3.0.3
DefaultDirName={localappdata}\Programs\QuotaMiniBeta
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DisableProgramGroupPage=yes
OutputBaseFilename=QuotaMini-0.3.0-beta.3-win-x64
SetupIconFile=..\assets\QuotaMini.ico
UninstallDisplayIcon={app}\QuotaMini.exe
Compression=lzma2/normal
SolidCompression=yes
WizardStyle=modern
AppMutex=Local\QuotaMini.Desktop.Beta03
CloseApplications=no
[Languages]
Name: "chinesesimp"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"
[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion
[Icons]
Name: "{userprograms}\Quota Mini Beta"; Filename: "{app}\QuotaMini.exe"
Name: "{userdesktop}\Quota Mini Beta"; Filename: "{app}\QuotaMini.exe"
Name: "{userprograms}\卸载 Quota Mini Beta"; Filename: "{uninstallexe}"
[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "QuotaMiniBeta"; Flags: dontcreatekey uninsdeletevalue
[Run]
Filename: "{app}\QuotaMini.exe"; Flags: nowait postinstall skipifsilent
