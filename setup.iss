; EA-Key3.1 64 位兼容版 —— Inno Setup 脚本
; 打包内容：忆捷 EA-Key3.1 原版程序 + 本项目的 x86 右键宿主
#define MyAppName "EA-Key3.1 64 位兼容版"
#define MyAppVersion "1.3.0"
#define MyAppPublisher "zgs7157"
#define MyAppURL "https://github.com/zgs7157/EAKey-X64-Compat"
#define MyHostExe "EAKeyX64Host.exe"

[Setup]
AppId={{7F3C1A62-9E4B-4D7A-8C51-2B8A6E5D4F19}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}/releases
DefaultDirName={code:GetDefaultDir}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
DisableStartupPrompt=yes
AllowNoIcons=yes
OutputDir=D:\APP\EAKeyX64\dist
OutputBaseFilename=EAKeyX64Compat_Setup_v{#MyAppVersion}
SetupIconFile=D:\APP\EAKeyX64\src\app.ico
UninstallDisplayIcon={app}\{#MyHostExe}
UninstallDisplayName={#MyAppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
LicenseFile=D:\APP\EAKeyX64\src\LICENSE
InfoBeforeFile=D:\APP\EAKeyX64\src\使用说明.txt
VersionInfoVersion=1.3.0.0
VersionInfoDescription={#MyAppName} 安装程序
VersionInfoProductName={#MyAppName}
VersionInfoCompany={#MyAppPublisher}

[Languages]
Name: "cn"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Files]
; 本项目的 32 位右键宿主
Source: "D:\APP\EAKeyX64\out\{#MyHostExe}"; DestDir: "{app}"; Flags: ignoreversion
; 忆捷 EA-Key3.1 原版程序（随包分发以便解密的 .enc 文件可用）
Source: "D:\EA\EA-Key3.1.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "D:\EA\PSFSafe.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "D:\EA\EALogo.jpg"; DestDir: "{app}"; Flags: ignoreversion
Source: "D:\APP\EAKeyX64\src\使用说明.txt"; DestDir: "{app}"; Flags: ignoreversion isreadme
Source: "D:\APP\EAKeyX64\src\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "D:\APP\EAKeyX64\src\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "D:\APP\EAKeyX64\src\SECURITY.md"; DestDir: "{app}"; Flags: ignoreversion

[Registry]
; —— 加密：挂到所有文件/文件夹 ——
Root: HKCR; Subkey: "*\shell\EAKeyEncrypt"; ValueType: string; ValueName: ""; ValueData: "EA-Key3.1 加密（永久，只留 .ENC）"; Flags: uninsdeletekey
Root: HKCR; Subkey: "*\shell\EAKeyEncrypt"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#MyHostExe},0"
Root: HKCR; Subkey: "*\shell\EAKeyEncrypt\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyHostExe}"" --encrypt ""%1"""
; —— 临时加密：设定秒/分钟/小时后自动解密 ——
Root: HKCR; Subkey: "*\shell\EAKeyTempEncrypt"; ValueType: string; ValueName: ""; ValueData: "EA-Key3.1 临时加密（到点自动解密）"; Flags: uninsdeletekey
Root: HKCR; Subkey: "*\shell\EAKeyTempEncrypt"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#MyHostExe},0"
Root: HKCR; Subkey: "*\shell\EAKeyTempEncrypt\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyHostExe}"" --temp ""%1"""
; —— 解密：只挂到 .enc ——
Root: HKCR; Subkey: "SystemFileAssociations\.enc\shell\EAKeyDecrypt"; ValueType: string; ValueName: ""; ValueData: "EA-Key3.1 解密（永久）"; Flags: uninsdeletekey
Root: HKCR; Subkey: "SystemFileAssociations\.enc\shell\EAKeyDecrypt"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#MyHostExe},0"
Root: HKCR; Subkey: "SystemFileAssociations\.enc\shell\EAKeyDecrypt\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyHostExe}"" --decrypt ""%1"""
; —— 临时解密：还原明文给我看，到点自动回加密并删明文 ——
Root: HKCR; Subkey: "SystemFileAssociations\.enc\shell\EAKeyTempDecrypt"; ValueType: string; ValueName: ""; ValueData: "EA-Key3.1 临时解密（到点自动回加密）"; Flags: uninsdeletekey
Root: HKCR; Subkey: "SystemFileAssociations\.enc\shell\EAKeyTempDecrypt"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#MyHostExe},0"
Root: HKCR; Subkey: "SystemFileAssociations\.enc\shell\EAKeyTempDecrypt\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyHostExe}"" --temp-decrypt ""%1"""
; —— 双击 .enc 直接解密（若系统尚未关联 .enc）——
Root: HKCR; Subkey: ".enc"; ValueType: string; ValueName: ""; ValueData: "PSENCFile"; Flags: uninsdeletekey; Check: NeedEncAssoc
Root: HKCR; Subkey: "PSENCFile\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\EA-Key3.1.exe"" ""%1"""; Flags: uninsdeletekey; Check: NeedEncAssoc

[Run]
; 用 32 位 regsvr32 注册 shell 扩展（这是整个兼容方案的前提）
Filename: "{syswow64}\regsvr32.exe"; Parameters: "/s ""{app}\PSFSafe.dll"""; StatusMsg: "正在注册 EA-Key 解密组件..."; Flags: runhidden waituntilterminated
Filename: "{app}\{#MyHostExe}"; Description: "查看使用说明（右键菜单已就绪）"; Flags: postinstall nowait skipifsilent unchecked

[UninstallRun]
Filename: "{syswow64}\regsvr32.exe"; Parameters: "/s /u ""{app}\PSFSafe.dll"""; Flags: runhidden waituntilterminated; RunOnceId: "UnregPsfSafe"

[Code]
function GetDefaultDir(Param: String): String;
begin
  { 遵循用户习惯：优先安装到 D 盘 }
  if DirExists('D:\') then
    Result := 'D:\EA'
  else
    Result := ExpandConstant('{autopf}\EAKeyX64');
end;

function NeedEncAssoc(): Boolean;
var
  Cur: String;
begin
  { .enc 已被别的程序占用时不覆盖 }
  Result := not RegQueryStringValue(HKEY_CLASSES_ROOT, '.enc', '', Cur) or (Cur = '');
end;
