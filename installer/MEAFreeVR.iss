#define MyAppName "MEA Free VR"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "MEA Free VR contributors"
#define MyAppExeName "MEAFreeVR.exe"

[Setup]
AppId={{8E4B1C2A-7D3F-4A96-B5E1-3C9D6F2A1B47}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
VersionInfoVersion=1.0.0.0
VersionInfoProductVersion=1.0.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription=MEA Free VR Setup
VersionInfoProductName={#MyAppName}
DefaultDirName={localappdata}\Programs\MEA Free VR
DefaultGroupName=Mass Effect Andromeda Free VR
DisableProgramGroupPage=yes
DisableWelcomePage=no
AllowNoIcons=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#ifdef SignPathPrepare
; SignPath pass 1: write the unsigned uninstaller engine, then stop.
OutputDir=build\signpath\pre
#else
OutputDir=dist
#endif
OutputBaseFilename=MEAFreeVR-Setup-{#MyAppVersion}
SetupIconFile=assets\meavr.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
InfoBeforeFile=installer\BEFORE-YOU-INSTALL.txt
LicenseFile=LICENSE.txt
AppMutex=MEAFreeVR_SingleInstance
CloseApplications=yes
RestartApplications=no
SetupLogging=yes
SourceDir=..

; build.ps1 defines SignedBuild and the meavr Sign Tool command when a signing
; certificate is configured. Inno Setup then signs Setup, the generated
; uninstaller, and the temporary self-copies used by Setup.
#ifdef SignedBuild
SignTool=meavr
SignedUninstaller=yes
SignToolRetryCount=3
SignToolRetryDelay=2000
#endif

; SignPath signs the uninstaller engine separately and embeds it in pass 2.
#ifdef SignPathPrepare
SignedUninstaller=yes
SignedUninstallerDir=build\signpath\uninstaller
#endif

#ifdef SignPathFinal
SignedUninstaller=yes
SignedUninstallerDir=build\signpath\uninstaller
#endif

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce

[Files]
Source: "build\app\MEAFreeVR.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "docs\README.txt"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "docs\FIRST-PERSON-MODS.txt"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "LICENSE.txt"; DestDir: "{app}\docs"; Flags: ignoreversion

[Icons]
Name: "{group}\Mass Effect Andromeda Free VR"; Filename: "{app}\{#MyAppExeName}"; Parameters: "--launch"; Comment: "Install the free VR mod and launch Mass Effect: Andromeda"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{group}\MEA Free VR"; Filename: "{app}\{#MyAppExeName}"; Comment: "MEA Free VR setup and launcher"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{group}\First-person mods guide"; Filename: "{app}\docs\FIRST-PERSON-MODS.txt"
Name: "{group}\Uninstall MEA Free VR"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Mass Effect Andromeda Free VR"; Filename: "{app}\{#MyAppExeName}"; Parameters: "--launch"; Tasks: desktopicon; Comment: "Install the free VR mod and launch Mass Effect: Andromeda"; IconFilename: "{app}\{#MyAppExeName}"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Open MEA Free VR to install the free VR stack"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{app}\{#MyAppExeName}"; Parameters: "--uninstall-mod"; Flags: runhidden waituntilterminated; RunOnceId: "RemoveGeo11Mod"

[UninstallDelete]
Type: filesandordirs; Name: "{localappdata}\MEAFreeVR"
