; ClickShow++ 安装包脚本（full = 自包含，lite = 需 .NET 8 桌面运行时）
#define MyAppName "ClickShow++"
#define MyAppVersion "3.4.0"
#define MyAppExeName "ClickShow.exe"

#ifndef BuildFlavor
  #define BuildFlavor "full"
#endif

#if BuildFlavor == "lite"
  #define PublishDir "..\publish-fd"
  #define SetupSuffix "-lite"
#else
  #define PublishDir "..\publish"
  #define SetupSuffix ""
#endif

[Setup]
AppId={{8D5F0C32-9A47-4E5B-B61A-3F2D5C8E9A10}}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=zhonglixun
AppPublisherURL=https://github.com/zhonglixun/ClickShowPlusPlus
VersionInfoVersion={#MyAppVersion}
DefaultDirName={autopf}\ClickShow
DisableDirPage=no
; Allow a drive root as input only. Normalize before leaving wpSelectDir,
; and refuse a bare root at install time even for unattended installs.
AllowRootDirectory=yes
AppendDefaultDirName=yes
DefaultGroupName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
OutputDir=Output
OutputBaseFilename=ClickShow-Setup-{#MyAppVersion}{#SetupSuffix}
Compression=lzma2
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
CloseApplications=yes
RestartApplications=no
WizardStyle=modern

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "zhcn"; MessagesFile: "ChineseSimplified.isl"
Name: "ja"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "ko"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"

[CustomMessages]
en.taskDesktop=Create a &desktop shortcut
en.taskStartMenu=Create a &Start Menu item
en.runApp=&Launch ClickShow
en.liteNote=The Lite edition requires the .NET 8 Desktop Runtime (x64), installed separately.
en.runtimeRequired=This is the Lite build and needs the .NET 8 Desktop Runtime (x64), which was not found on this PC. Click Yes to open the download page, install the runtime, then run this installer again.
zhcn.taskDesktop=创建桌面快捷方式(&D)
zhcn.taskStartMenu=创建开始菜单项(&S)
zhcn.runApp=运行 ClickShow(&R)
zhcn.liteNote=精简版需要单独安装 .NET 8 桌面运行时（x64）。
zhcn.runtimeRequired=这是精简版，需要安装 .NET 8 桌面运行时（x64），但本机没有检测到。点「是」打开下载页面，安装完成后重新运行本安装程序。
ja.taskDesktop=デスクトップにショートカットを作成(&D)
ja.taskStartMenu=スタートメニューに項目を作成(&S)
ja.runApp=ClickShow を起動(&L)
ja.liteNote=Lite 版では .NET 8 デスクトップ ランタイム（x64）を別途インストールする必要があります。
ja.runtimeRequired=これは Lite 版で、.NET 8 デスクトップ ランタイム（x64）が必要ですが、見つかりません。「はい」でダウンロード ページを開き、インストール後に再実行してください。
ko.taskDesktop=바탕 화면 바로 가기 만들기(&D)
ko.taskStartMenu=시작 메뉴 항목 만들기(&S)
ko.runApp=ClickShow 실행(&R)
ko.liteNote=Lite 버전은 .NET 8 데스크톱 런타임(x64)을 별도로 설치해야 합니다.
ko.runtimeRequired=Lite 버전은 .NET 8 데스크톱 런타임(x64)이 필요하지만 찾을 수 없습니다. '예'를 눌러 다운로드 페이지를 열고 설치 후 다시 실행하세요.
es.taskDesktop=Crear acceso &directo en el escritorio
es.taskStartMenu=Crear elemento en el menú &Inicio
es.runApp=&Ejecutar ClickShow
es.liteNote=La edición Lite requiere instalar por separado .NET 8 Desktop Runtime (x64).
es.runtimeRequired=Esta versión Lite requiere .NET 8 Desktop Runtime (x64) y no se ha encontrado. Pulsa Sí para abrir la página de descarga, instálalo y vuelve a ejecutar.
fr.taskDesktop=Créer un raccourci sur le &bureau
fr.taskStartMenu=Créer un élément dans le menu &Démarrer
fr.runApp=&Lancer ClickShow
fr.liteNote=La version Lite nécessite l’installation séparée de .NET 8 Desktop Runtime (x64).
fr.runtimeRequired=Cette version Lite nécessite .NET 8 Desktop Runtime (x64), introuvable. Cliquez sur Oui pour ouvrir la page de téléchargement, puis relancez.
de.taskDesktop=&Desktopverknüpfung erstellen
de.taskStartMenu=Eintrag im &Startmenü erstellen
de.runApp=&ClickShow starten
de.liteNote=Für die Lite-Version muss die .NET 8 Desktop Runtime (x64) separat installiert werden.
de.runtimeRequired=Diese Lite-Version benötigt die .NET 8 Desktop Runtime (x64), die nicht gefunden wurde. „Ja“ öffnet die Downloadseite; danach das Setup erneut starten.
ptbr.taskDesktop=Criar atalho na &área de trabalho
ptbr.taskStartMenu=Criar item no menu &Iniciar
ptbr.runApp=&Executar o ClickShow
ptbr.liteNote=A edição Lite requer a instalação separada do .NET 8 Desktop Runtime (x64).
ptbr.runtimeRequired=A versão Lite requer o .NET 8 Desktop Runtime (x64), que não foi encontrado. Clique em Sim para abrir a página de download e execute o instalador novamente.
ru.taskDesktop=Создать ярлык на &рабочем столе
ru.taskStartMenu=Создать пункт в меню «&Пуск»
ru.runApp=&Запустить ClickShow
ru.liteNote=Для версии Lite необходимо отдельно установить .NET 8 Desktop Runtime (x64).
ru.runtimeRequired=Для облегчённой версии нужен .NET 8 Desktop Runtime (x64), но он не найден. Нажмите «Да», чтобы открыть страницу загрузки, затем запустите установку снова.
it.taskDesktop=Crea &collegamento sul desktop
it.taskStartMenu=Crea voce nel menu &Start
it.runApp=&Avvia ClickShow
it.liteNote=La versione Lite richiede l’installazione separata di .NET 8 Desktop Runtime (x64).
it.runtimeRequired=La versione Lite richiede .NET 8 Desktop Runtime (x64), non trovato. Premi Sì per aprire la pagina di download, poi riesegui il programma di installazione.

[Tasks]
Name: "desktopicon"; Description: "{cm:taskDesktop}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "startmenuicon"; Description: "{cm:taskStartMenu}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

#if BuildFlavor == "lite"
[InstallDelete]
Type: files; Name: "{app}\DOTNET-THIRD-PARTY-NOTICES.txt"
Type: files; Name: "{app}\D3DCompiler_47_cor3.dll"
Type: files; Name: "{app}\PenImc_cor3.dll"
Type: files; Name: "{app}\PresentationNative_cor3.dll"
Type: files; Name: "{app}\vcruntime140_cor3.dll"
Type: files; Name: "{app}\wpfgfx_cor3.dll"
#endif

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: startmenuicon
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"; Tasks: startmenuicon
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:runApp}"; Flags: nowait postinstall skipifsilent

[Code]
function IsInstallRoot(const Dir: String): Boolean;
begin
  Result := AddBackslash(Dir) = AddBackslash(ExtractFileDrive(Dir));
end;

// 根目录保护：用户选择磁盘根目录时自动套一层 ClickShow 文件夹。
function NextButtonClick(CurPageID: Integer): Boolean;
var
  Dir: String;
begin
  Result := True;
  if CurPageID = wpSelectDir then
  begin
    Dir := WizardForm.DirEdit.Text;
    if IsInstallRoot(Dir) then
      WizardForm.DirEdit.Text := AddBackslash(Dir) + 'ClickShow';
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if IsInstallRoot(ExpandFileName(ExpandConstant('{app}'))) then
    Result := SetupMessage(msgInvalidPath);
end;

procedure InitializeWizard();
begin
#if BuildFlavor == "lite"
  WizardForm.WelcomeLabel2.Caption :=
    WizardForm.WelcomeLabel2.Caption + #13#10#13#10 + ExpandConstant('{cm:liteNote}');
#endif
end;

#if BuildFlavor == "lite"
function HasDotNet8DesktopRuntime(): Boolean;
var
  FindRec: TFindRec;
  BaseDir: String;
  Names: TArrayOfString;
  I: Integer;
begin
  Result := False;
  BaseDir := ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App');
  if FindFirst(BaseDir + '\8.*', FindRec) then
  begin
    Result := True;
    FindClose(FindRec);
  end;
  if Result then
    Exit;
  if RegGetSubkeyNames(HKLM, 'SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall', Names) then
    for I := 0 to GetArrayLength(Names) - 1 do
      if Pos('Microsoft Windows Desktop Runtime - 8.', Names[I]) = 1 then
      begin
        Result := True;
        Exit;
      end;
  if RegGetSubkeyNames(HKLM, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall', Names) then
    for I := 0 to GetArrayLength(Names) - 1 do
      if Pos('Microsoft Windows Desktop Runtime - 8.', Names[I]) = 1 then
      begin
        Result := True;
        Exit;
      end;
end;
// 安装前检测：两版均由 CloseApplications=yes 检测并提示关闭占用目标文件的程序。
// Lite 还需确认已安装桌面运行时。
function InitializeSetup(): Boolean;
var
  ResultCode: Integer;
begin
  Result := True;
  if not HasDotNet8DesktopRuntime() then
  begin
    if MsgBox(ExpandConstant('{cm:runtimeRequired}'), mbError, MB_YESNO) = IDYES then
      ShellExec('open', 'https://dotnet.microsoft.com/download/dotnet/8.0', '', '', SW_SHOWNORMAL, ewNoWait, ResultCode);
    Result := False;
    Exit;
  end;
end;
#endif

