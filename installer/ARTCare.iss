#define AppName "ARTCare"
#define AppExe "ARTCare.exe"
#define BuildDir "build"
#define AppVersion "1.0"

[Setup]
AppId=ARTCare
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
DefaultDirName={localappdata}\Programs\{#AppName}
PrivilegesRequired=lowest
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
SetupIconFile=..\app.ico
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=output
OutputBaseFilename={#AppName}_v{#AppVersion}
Compression=lzma2
SolidCompression=yes
MinVersion=10.0

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "..\bin\Release\\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\Release\{#AppExe}.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\Release\*.dll"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
Source: "..\bin\Release\*.xlsx"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\Release\LegacyExcel.xlsm"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\Release\artwhitecard.pdf"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\Release\*RegimenProperties.xml"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\Release\OpenMRS_Lite_Properties.xml"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\Release\myanmaraddresshierarchy.xml"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\Release\NLog.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\Release\Helpers\Fonts\*.ttf"; DestDir: "{app}\Helpers\Fonts"; Flags: ignoreversion
Source: "..\bin\Release\images\lfu-fix.png"; DestDir: "{app}\images"; Flags: ignoreversion
Source: "..\bin\Release\HealthCare_Properties.xml"; DestDir: "{app}"; Flags: onlyifdoesntexist uninsneveruninstall
Source: "..\bin\Release\AppSystem_Properties.xml"; DestDir: "{app}"; Flags: onlyifdoesntexist uninsneveruninstall

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{userdesktop}\{#AppName} v{#AppVersion}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Description: "Launch ARTCare"; Flags: nowait postinstall skipifsilent

[Code]
function InitializeSetup(): Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM32, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release)
    and (Release >= 394254);
  if not Result then
    MsgBox('ARTCare requires Microsoft .NET Framework 4.6.1 or later. Install it and run Setup again.', mbError, MB_OK);
end;
