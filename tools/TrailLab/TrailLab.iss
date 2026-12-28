#define Build "bin\Release\net8.0-windows"

[Setup]
AppId=ClickShow.TrailLab
AppName=TrailLab
AppVersion=1.0.0
DefaultDirName={localappdata}\Programs\TrailLab
DisableDirPage=no
DisableProgramGroupPage=yes
AllowRootDirectory=yes
AppendDefaultDirName=yes
UsePreviousAppDir=yes
PrivilegesRequired=lowest
CloseApplications=yes
RestartApplications=no
UninstallDisplayIcon={app}\TrailLab.exe
OutputDir=bin\setup
OutputBaseFilename=TrailLab-Setup
WizardStyle=modern

[Languages]
Name: "zhcn"; MessagesFile: "..\..\installer\ChineseSimplified.isl"

[Tasks]
Name: "desktop"; Description: "创建桌面快捷方式"
Name: "startmenu"; Description: "创建开始菜单项"

[Files]
Source: "{#Build}\TrailLab.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Build}\TrailLab.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Build}\TrailLab.deps.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Build}\TrailLab.runtimeconfig.json"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autodesktop}\TrailLab"; Filename: "{app}\TrailLab.exe"; Tasks: desktop
Name: "{autoprograms}\TrailLab"; Filename: "{app}\TrailLab.exe"; Tasks: startmenu

[Code]
function IsRoot(const Dir: String): Boolean;
var
  Full: String;
begin
  Full := ExpandFileName(Dir);
  Result := AddBackslash(Full) = AddBackslash(ExtractFileDrive(Full));
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID = wpSelectDir) and IsRoot(WizardForm.DirEdit.Text) then
    WizardForm.DirEdit.Text := AddBackslash(ExpandFileName(WizardForm.DirEdit.Text)) + 'TrailLab';
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if IsRoot(ExpandConstant('{app}')) then
    Result := SetupMessage(msgInvalidPath);
end;
