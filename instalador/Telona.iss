; Compilado por scripts\gerar-instalador.ps1, que informa Versao, Origem e Icone.
#define App "Telona"
#define Porta "47321"
#define Regra "Telona (celular)"
#define Id "2F4E9A16-83D7-4C1B-A6E2-9D50C7B1E834"

[Setup]
AppId={{{#Id}}
AppName={#App}
AppVersion={#Versao}
AppVerName={#App} {#Versao}
VersionInfoVersion={#Versao}
DefaultDirName={autopf}\{#App}
DisableProgramGroupPage=yes
; So para o usuario, sem administrador. /ALLUSERS e como as copias para todos (ate a 0.2.1) pedem a atualizacao (MigrateToUser).
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=commandline
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
ChangesAssociations=yes
AppMutex=Local\Telona.Running
OutputDir=saida
OutputBaseFilename=Telona-{#Versao}-instalador
SetupIconFile={#Icone}
UninstallDisplayIcon={app}\programa\Telona.exe
UninstallDisplayName={#App}
Compression=lzma2/max
SolidCompression=yes
LZMAUseSeparateProcess=yes
LZMANumBlockThreads=4
WizardStyle=modern
; Segue o idioma do Windows, sem perguntar: portugues, espanhol ou, nos demais, o primeiro da lista.
ShowLanguageDialog=no
UsePreviousLanguage=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[CustomMessages]
en.PhoneTask=Allow phone control (lets Telona through the firewall, for the local network only; Windows asks for administrator permission)
ptbr.PhoneTask=Permitir o controle pelo celular (libera o Telona no firewall, só para a rede local; o Windows pede permissão de administrador)
es.PhoneTask=Permitir el control desde el celular (permite Telona en el firewall, solo para la red local; Windows pide permiso de administrador)
en.PhoneGroup=Phone:
ptbr.PhoneGroup=Celular:
es.PhoneGroup=Celular:
en.LinksTask=Offer Telona as a default app for links, to open YouTube ones (you choose it later, in Windows)
ptbr.LinksTask=Oferecer o Telona como app padrão de links, para abrir os do YouTube (a escolha é feita depois, no Windows)
es.LinksTask=Ofrecer Telona como app predeterminada de enlaces, para abrir los de YouTube (la elección se hace después, en Windows)
en.LinksGroup=Experimental:
ptbr.LinksGroup=Experimental:
es.LinksGroup=Experimental:
en.LinkType=YouTube link
ptbr.LinkType=Link do YouTube
es.LinkType=Enlace de YouTube
en.LinksDescription=Opens YouTube videos in Telona and other links in your browser.
ptbr.LinksDescription=Abre os vídeos do YouTube no Telona e os outros links no navegador.
es.LinksDescription=Abre los videos de YouTube en Telona y los demás enlaces en el navegador.
en.AllowingPhone=Allowing phone control...
ptbr.AllowingPhone=Liberando o controle pelo celular...
es.AllowingPhone=Permitiendo el control desde el celular...
en.OldNotRemoved=The earlier version was not removed. You can uninstall it in Settings > Apps.
ptbr.OldNotRemoved=A versão anterior não foi removida. Você pode desinstalá-la em Configurações > Aplicativos.
es.OldNotRemoved=No se quitó la versión anterior. Puedes desinstalarla en Configuración > Aplicaciones.
en.NotClosed=Telona did not close in time. Close it and try again.
ptbr.NotClosed=O Telona não fechou a tempo. Feche-o e tente de novo.
es.NotClosed=Telona no se cerró a tiempo. Ciérralo y vuelve a intentarlo.
en.InstallingWebView2=Installing Microsoft Edge WebView2...
ptbr.InstallingWebView2=Instalando o Microsoft Edge WebView2...
es.InstallingWebView2=Instalando Microsoft Edge WebView2...
en.WebView2Failed=Microsoft Edge WebView2, which Telona needs, could not be installed.%nDownload it from https://developer.microsoft.com/microsoft-edge/webview2/
ptbr.WebView2Failed=Não foi possível instalar o Microsoft Edge WebView2, necessário para o Telona.%nBaixe em https://developer.microsoft.com/microsoft-edge/webview2/
es.WebView2Failed=No se pudo instalar Microsoft Edge WebView2, necesario para Telona.%nDescárgalo de https://developer.microsoft.com/microsoft-edge/webview2/
en.DeleteData=Also delete Telona's sign-in and preferences?%nChoose No if you plan to reinstall.
ptbr.DeleteData=Apagar também o login e as preferências do Telona?%nEscolha Não se pretende reinstalar.
es.DeleteData=¿Eliminar también el inicio de sesión y las preferencias de Telona?%nElige No si piensas reinstalarlo.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "celular"; Description: "{cm:PhoneTask}"; GroupDescription: "{cm:PhoneGroup}"; Flags: unchecked
Name: "links"; Description: "{cm:LinksTask}"; GroupDescription: "{cm:LinksGroup}"; Flags: unchecked

[InstallDelete]
; Ao atualizar, evita sobras de arquivos da versao anterior.
Type: filesandordirs; Name: "{app}\programa"; Check: not IsBackgroundUpdate
Type: filesandordirs; Name: "{app}\novo"

[UninstallDelete]
; As atualizacoes trocam a pasta inteira, e nem todos os arquivos dela constam no registro do desinstalador.
Type: filesandordirs; Name: "{app}\programa"
Type: filesandordirs; Name: "{app}\novo"
Type: filesandordirs; Name: "{app}\antigo"

[Files]
Source: "{#Origem}\*"; DestDir: "{code:FilesDir}"; Excludes: "*.pdb,Microsoft.Web.WebView2*.xml"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#App}"; Filename: "{app}\programa\Telona.exe"
Name: "{autodesktop}\{#App}"; Filename: "{app}\programa\Telona.exe"; Tasks: desktopicon

[Registry]
; telona:https://... abre um video a partir de um favorito do navegador, sem mexer nos apps padrao.
Root: HKA; Subkey: "Software\Classes\telona"; ValueType: string; ValueData: "URL:Telona"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\telona"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\telona\DefaultIcon"; ValueType: string; ValueData: "{app}\programa\Telona.exe,0"
Root: HKA; Subkey: "Software\Classes\telona\shell\open\command"; ValueType: string; ValueData: """{app}\programa\Telona.exe"" ""%1"""

; Oferece o Telona como app padrao de links; quem escolhe e o usuario, nas Configuracoes do Windows.
; Quem ja tinha o registro o mantem ao atualizar, mesmo sem a tarefa marcada.
; O Telona abre os videos do YouTube e repassa os demais links ao navegador.
Root: HKA; Subkey: "Software\Classes\Telona.Link"; ValueType: string; ValueData: "{cm:LinkType}"; Flags: uninsdeletekey; Tasks: links
Root: HKA; Subkey: "Software\Classes\Telona.Link"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""; Tasks: links
Root: HKA; Subkey: "Software\Classes\Telona.Link\Application"; ValueType: string; ValueName: "ApplicationName"; ValueData: "Telona"; Tasks: links
Root: HKA; Subkey: "Software\Classes\Telona.Link\DefaultIcon"; ValueType: string; ValueData: "{app}\programa\Telona.exe,0"; Tasks: links
Root: HKA; Subkey: "Software\Classes\Telona.Link\shell\open\command"; ValueType: string; ValueData: """{app}\programa\Telona.exe"" ""%1"""; Tasks: links
Root: HKA; Subkey: "Software\Telona"; Flags: uninsdeletekeyifempty; Tasks: links
Root: HKA; Subkey: "Software\Telona\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "Telona"; Flags: uninsdeletekey; Tasks: links
Root: HKA; Subkey: "Software\Telona\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "{cm:LinksDescription}"; Tasks: links
Root: HKA; Subkey: "Software\Telona\Capabilities\URLAssociations"; ValueType: string; ValueName: "http"; ValueData: "Telona.Link"; Tasks: links
Root: HKA; Subkey: "Software\Telona\Capabilities\URLAssociations"; ValueType: string; ValueName: "https"; ValueData: "Telona.Link"; Tasks: links
Root: HKA; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "Telona"; ValueData: "Software\Telona\Capabilities"; Flags: uninsdeletevalue; Tasks: links

[Run]
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=all program=""{app}\programa\Telona.exe"""; Flags: runhidden; Check: IsAdminInstallMode and not IsUpdate
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#Regra} TCP"" dir=in action=allow program=""{app}\programa\Telona.exe"" protocol=TCP localport={#Porta} remoteip=LocalSubnet profile=any"; Flags: runhidden; Check: IsAdminInstallMode and not IsUpdate; Tasks: celular
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#Regra} UDP"" dir=in action=allow program=""{app}\programa\Telona.exe"" protocol=UDP localport=1900 remoteip=LocalSubnet profile=any"; Flags: runhidden; Check: IsAdminInstallMode and not IsUpdate; Tasks: celular
; Instalado so para o usuario, o proprio Telona pede a permissao; nas atualizacoes as regras ja existem.
Filename: "{app}\programa\Telona.exe"; Parameters: "--liberar-celular"; StatusMsg: "{cm:AllowingPhone}"; Check: not IsAdminInstallMode and not IsUpdate and not HasAllUsersCopy; Tasks: celular
Filename: "{app}\programa\Telona.exe"; Description: "{cm:LaunchProgram,{#App}}"; Flags: nowait postinstall skipifsilent runasoriginaluser
; Atualizacao iniciada pela 0.2.0 ou 0.2.1: reabre sozinho, sem privilegios de administrador.
Filename: "{app}\programa\Telona.exe"; Parameters: "--atualizado"; Flags: nowait runasoriginaluser; Check: IsSelfUpdate

[UninstallRun]
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=all program=""{app}\programa\Telona.exe"""; Flags: runhidden; RunOnceId: "firewall"; Check: IsAdminInstallMode

[Code]
const
  WebView2Key = 'Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';
  WebView2Url = 'https://go.microsoft.com/fwlink/p/?LinkId=2124703';
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{{#Id}}_is1';
  FirewallKey = 'SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\FirewallRules';
  UrlKey = 'Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\';
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

var
  LastPercent: Integer;
  TasksShown: Boolean;

{ 1: o app fecha antes da instalacao (0.2.0 e 0.2.1). 2: ele mostra o progresso e so fecha para a troca das pastas. }
function IsSelfUpdate: Boolean;
begin
  Result := ExpandConstant('{param:ATUALIZAR|0}') = '1';
end;

function IsBackgroundUpdate: Boolean;
begin
  Result := ExpandConstant('{param:ATUALIZAR|0}') = '2';
end;

function IsUpdate: Boolean;
begin
  Result := IsSelfUpdate or IsBackgroundUpdate;
end;

{ A pasta da copia para todos os usuarios, quando esta instalacao a substitui (MigrateToUser). }
function MigratedDir: String;
begin
  Result := ExpandConstant('{param:MIGRAR}');
end;

function PhoneRules(Dir: String): String;
var
  Add: String;
begin
  Add := ExpandConstant('"{sys}\netsh.exe"') + ' advfirewall firewall add rule dir=in action=allow remoteip=LocalSubnet profile=any program="' +
    Dir + '\programa\{#App}.exe" name="{#Regra} ';
  Result := Add + 'TCP" protocol=TCP localport={#Porta} & ' + Add + 'UDP" protocol=UDP localport=1900';
end;

function FilesDir(Param: String): String;
begin
  if IsBackgroundUpdate then Result := ExpandConstant('{app}\novo')
  else Result := ExpandConstant('{app}\programa');
end;

function WaitAppClosed: Boolean;
var
  I: Integer;
begin
  Result := True;
  for I := 1 to 100 do
  begin
    if not CheckForMutexes('Local\Telona.Process') then Exit;
    Sleep(200);
  end;
  Result := False;
end;

{ Sem privilegios de administrador apenas: elevado, nao gravar num caminho que o usuario controla. }
procedure CurInstallProgressChanged(CurProgress, MaxProgress: Integer);
var
  Percent: Integer;
begin
  if not IsBackgroundUpdate or IsAdminInstallMode or (MaxProgress < 100) then Exit;
  Percent := CurProgress div (MaxProgress div 100);
  if Percent = LastPercent then Exit;
  LastPercent := Percent;
  SaveStringToFile(ExpandConstant('{param:PROGRESSO}'), IntToStr(Percent), False);
end;

{ Move tudo o que ha numa pasta. Se algo falhar, desfaz e devolve False. }
function MoveContents(const Source, Dest: String): Boolean;
var
  Names: TStringList;
  Item: TFindRec;
  I, J: Integer;
begin
  Result := True;
  Names := TStringList.Create;
  try
    if FindFirst(Source + '\*', Item) then
    try
      repeat
        if (Item.Name <> '.') and (Item.Name <> '..') then Names.Add(Item.Name);
      until not FindNext(Item);
    finally
      FindClose(Item);
    end;
    ForceDirectories(Dest);
    for I := 0 to Names.Count - 1 do
      if not RenameFile(Source + '\' + Names[I], Dest + '\' + Names[I]) then
      begin
        Result := False;
        for J := I - 1 downto 0 do RenameFile(Dest + '\' + Names[J], Source + '\' + Names[J]);
        Exit;
      end;
  finally
    Names.Free;
  end;
end;

{ Os atalhos que o usuario criou ou fixou na barra de tarefas apontam para a copia antiga, que vai ser apagada. }
procedure RetargetShortcuts(const Folder, OldExe, NewExe: String);
var
  Item: TFindRec;
  Shell, Link: Variant;
begin
  if not FindFirst(Folder + '\*.lnk', Item) then Exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    repeat
      try
        Link := Shell.CreateShortcut(Folder + '\' + Item.Name);
        if CompareText(Link.TargetPath, OldExe) = 0 then
        begin
          Link.TargetPath := NewExe;
          Link.WorkingDirectory := ExtractFileDir(NewExe);
          Link.Save;
        end;
      except
        Log(GetExceptionMessage);
      end;
    until not FindNext(Item);
  finally
    FindClose(Item);
  end;
end;

procedure RetargetFrom(const OldDir: String);
var
  OldExe, NewExe, Command: String;
begin
  OldExe := OldDir + '\programa\{#App}.exe';
  NewExe := ExpandConstant('{app}\programa\{#App}.exe');
  RetargetShortcuts(ExpandConstant('{userdesktop}'), OldExe, NewExe);
  RetargetShortcuts(ExpandConstant('{userprograms}'), OldExe, NewExe);
  RetargetShortcuts(ExpandConstant('{userstartup}'), OldExe, NewExe);
  RetargetShortcuts(ExpandConstant('{userappdata}\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar'), OldExe, NewExe);
  if RegQueryStringValue(HKCU, RunKey, '{#App}', Command) and (Pos(Lowercase(OldExe), Lowercase(Command)) > 0) then
    RegWriteStringValue(HKCU, RunKey, '{#App}', '"' + NewExe + '"');
end;

{ Avisa o Telona para fechar, troca as pastas e o reabre. Se a troca falhar, a versao atual continua no lugar. }
procedure SwapAndReopen;
var
  I, Code: Integer;
  Current, New, Old: String;
begin
  Current := ExpandConstant('{app}\programa');
  New := ExpandConstant('{app}\novo');
  Old := ExpandConstant('{app}\antigo');
  CreateMutex('Local\Telona.InstallerReady');
  if not WaitAppClosed then
  begin
    DelTree(New, True, True, True);
    Exit;
  end;
  DelTree(Old, True, True, True);
  { Troca o conteudo, e nao a pasta: aberto pelo atalho, o app a usa como pasta de trabalho, este instalador
    a herda, e o Windows nao deixa renomea-la. As tentativas esperam os processos do app terminarem. }
  for I := 1 to 15 do
  begin
    if MoveContents(Current, Old) then
    begin
      if not MoveContents(New, Current) then MoveContents(Old, Current);
      Break;
    end;
    Sleep(400);
  end;
  DelTree(New, True, True, True);
  if MigratedDir <> '' then
    RetargetFrom(MigratedDir) { quem reabre e o MigrateToUser, depois de apagar a copia antiga }
  else
    ExecAsOriginalUser(Current + '\Telona.exe', '--atualizado', ExpandConstant('{app}'), SW_SHOWNORMAL, ewNoWait, Code);
  DelTree(Old, True, True, True);
end;

function HasFirewallRule(const Exe: String): Boolean;
var
  Names: TArrayOfString;
  I: Integer;
  Rule: String;
begin
  Result := False;
  if not RegGetValueNames(HKLM64, FirewallKey, Names) then Exit;
  for I := 0 to GetArrayLength(Names) - 1 do
    if RegQueryStringValue(HKLM64, FirewallKey, Names[I], Rule) and (Pos('|app=' + Lowercase(Exe) + '|', Lowercase(Rule)) > 0) then
    begin
      Result := True;
      Exit;
    end;
end;

{ Ate a 0.2.1 a instalacao era para todos os usuarios. }
function FindAllUsersCopy(var Dir, Uninstaller: String): Boolean;
begin
  Result := RegQueryStringValue(HKLM64, UninstallKey, 'UninstallString', Uninstaller) and
    RegQueryStringValue(HKLM64, UninstallKey, 'InstallLocation', Dir);
  Uninstaller := RemoveQuotes(Uninstaller);
  Dir := RemoveBackslashUnlessRoot(Dir);
  if not FileExists(Uninstaller) then Result := False;
end;

procedure WaitRemoved(const Dir: String);
var
  I: Integer;
begin
  for I := 1 to 60 do
  begin
    if not FileExists(Dir + '\programa\{#App}.exe') and not FileExists(Dir + '\unins000.exe') then Exit;
    Sleep(250);
  end;
end;

{ Uma copia instalada para todos pediu a atualizacao, e a permissao de administrador ja foi dada. Aproveita-a para
  passar o app para a pasta do usuario: instala la sem privilegios, libera o celular e apaga a copia antiga. Dali em
  diante, atualizar nao pede permissao. False: nada mudou, e a atualizacao segue na pasta atual. }
function MigrateToUser: Boolean;
var
  OldDir, Uninstaller, NewDir, Tasks: String;
  Code: Integer;
begin
  Result := False;
  if not IsUpdate or not IsAdminInstallMode or not FindAllUsersCopy(OldDir, Uninstaller) then Exit;
  { O app baixa o instalador em AppData\Local\<app>\atualizacao. A pasta sai dai, e nao de localappdata, porque a
    permissao pode ter sido dada com a conta de outra pessoa. }
  NewDir := ExtractFileDir(ExtractFileDir(ExtractFileDir(ExpandConstant('{srcexe}')))) + '\Programs\{#App}';
  if FileExists(ExpandConstant('{commondesktop}\{#App}.lnk')) then Tasks := 'desktopicon';
  if RegValueExists(HKLM64, 'Software\RegisteredApplications', '{#App}') or RegValueExists(HKCU, 'Software\RegisteredApplications', '{#App}') then
  begin
    if Tasks <> '' then Tasks := Tasks + ',';
    Tasks := Tasks + 'links';
  end;
  Code := -1;
  { Pelo cmd: o Inno nega acesso ao proprio arquivo quando o instalador tenta abri-lo de novo. }
  ExecAsOriginalUser(ExpandConstant('{cmd}'), ExpandConstant('/d /s /c ""{srcexe}" ') + '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CURRENTUSER /ATUALIZAR=2' +
    ' /MIGRAR="' + OldDir + '" /DIR="' + NewDir + '" /TASKS="' + Tasks + '" /PROGRESSO="' + ExpandConstant('{param:PROGRESSO}') + '""',
    '', SW_HIDE, ewWaitUntilTerminated, Code);
  Log('Instalacao em ' + NewDir + ': codigo ' + IntToStr(Code));
  if (Code <> 0) or not FileExists(NewDir + '\programa\{#App}.exe') then Exit;
  Result := True;
  if HasFirewallRule(OldDir + '\programa\{#App}.exe') and not HasFirewallRule(NewDir + '\programa\{#App}.exe') then
    Exec(ExpandConstant('{cmd}'), '/d /s /c "' + PhoneRules(NewDir) + '"', '', SW_HIDE, ewWaitUntilTerminated, Code);
  if Exec(Uninstaller, '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '', SW_HIDE, ewWaitUntilTerminated, Code) then WaitRemoved(OldDir);
  ExecAsOriginalUser(NewDir + '\programa\{#App}.exe', '--atualizado', NewDir, SW_SHOWNORMAL, ewNoWait, Code);
end;

{ Instalador aberto a mao: apaga a copia para todos e libera o celular, com um unico pedido de permissao. }
procedure RemoveAllUsersCopy;
var
  OldDir, Uninstaller, Commands: String;
  Code: Integer;
begin
  if IsAdminInstallMode or not FindAllUsersCopy(OldDir, Uninstaller) then Exit;
  RetargetFrom(OldDir);
  if WizardIsTaskSelected('celular') and (Pos('%', ExpandConstant('{app}')) = 0) then
    Commands := ExpandConstant('"{sys}\netsh.exe" advfirewall firewall delete rule name=all program="{app}\programa\{#App}.exe" & ') +
      PhoneRules(ExpandConstant('{app}')) + ' & ';
  if ShellExec('runas', ExpandConstant('{cmd}'), '/d /s /c "' + Commands + '"' + Uninstaller + '" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART"',
    '', SW_HIDE, ewWaitUntilTerminated, Code) then WaitRemoved(OldDir)
  else SuppressibleMsgBox(CustomMessage('OldNotRemoved'), mbInformation, MB_OK, IDOK);
end;

function HasAllUsersCopy: Boolean;
var
  Dir, Uninstaller: String;
begin
  Result := not IsAdminInstallMode and FindAllUsersCopy(Dir, Uninstaller);
end;

{ Quem ja usa o Telona como app padrao de links perderia o registro junto com a copia antiga. }
procedure CurPageChanged(CurPageID: Integer);
var
  ProgId, OldDir, Uninstaller: String;
begin
  if (CurPageID <> wpSelectTasks) or TasksShown then Exit;
  TasksShown := True;
  if not RegQueryStringValue(HKCU, UrlKey + 'UserChoiceLatest\ProgId', 'ProgId', ProgId) then
    RegQueryStringValue(HKCU, UrlKey + 'UserChoice', 'ProgId', ProgId);
  if ProgId = 'Telona.Link' then WizardSelectTasks('links');
  if FindAllUsersCopy(OldDir, Uninstaller) and HasFirewallRule(OldDir + '\programa\{#App}.exe') then WizardSelectTasks('celular');
end;

{ Avisa o Telona de que a permissao foi dada: ele fecha e a instalacao continua. }
function InitializeSetup: Boolean;
begin
  Result := False;
  if MigrateToUser then Exit;
  if IsSelfUpdate and (IsAdmin or not IsAdminInstallMode) then
    CreateMutex('Local\Telona.InstallerReady');
  Result := True;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if IsSelfUpdate and not WaitAppClosed then
    Result := CustomMessage('NotClosed');
end;

function HasVersion(Root: Integer; Key: String): Boolean;
var
  V: String;
begin
  Result := RegQueryStringValue(Root, Key, 'pv', V) and (V <> '') and (V <> '0.0.0.0');
end;

function HasWebView2: Boolean;
begin
  Result := HasVersion(HKLM32, 'SOFTWARE\' + WebView2Key) or HasVersion(HKCU, 'Software\' + WebView2Key);
end;

{ O Windows 11 ja traz o WebView2; em alguns Windows 10 e preciso baixar da Microsoft. }
procedure CurStepChanged(CurStep: TSetupStep);
var
  Code: Integer;
begin
  if CurStep <> ssPostInstall then Exit;
  if IsBackgroundUpdate then
  begin
    SwapAndReopen;
    Exit;
  end;
  RemoveAllUsersCopy;
  if HasWebView2 then Exit;
  WizardForm.StatusLabel.Caption := CustomMessage('InstallingWebView2');
  try
    DownloadTemporaryFile(WebView2Url, 'webview2.exe', '', nil);
    Exec(ExpandConstant('{tmp}\webview2.exe'), '/silent /install', '', SW_HIDE, ewWaitUntilTerminated, Code);
  except
    Log(GetExceptionMessage);
  end;
  if not HasWebView2 then
    SuppressibleMsgBox(CustomMessage('WebView2Failed'), mbError, MB_OK, IDOK);
end;

{ As regras do firewall so saem com permissao de administrador: pedir apenas se elas existirem. }
procedure RemoveFirewallRules;
var
  Exe: String;
  Code: Integer;
begin
  Exe := ExpandConstant('{app}\programa\{#App}.exe');
  if not IsAdminInstallMode and not UninstallSilent and HasFirewallRule(Exe) then
    ShellExec('runas', ExpandConstant('{sys}\netsh.exe'), 'advfirewall firewall delete rule name=all program="' + Exe + '"',
      '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

{ O registro de app de links pode ter sido feito pela ajuda do Telona, e nao por este instalador. }
procedure RemoveLinksRegistration;
var
  Command: String;
begin
  if not RegQueryStringValue(HKCU, 'Software\Classes\{#App}.Link\shell\open\command', '', Command) or
    (Pos(Lowercase(ExpandConstant('{app}\')), Lowercase(Command)) = 0) then Exit;
  RegDeleteValue(HKCU, 'Software\RegisteredApplications', '{#App}');
  RegDeleteKeyIncludingSubkeys(HKCU, 'Software\{#App}\Capabilities');
  RegDeleteKeyIfEmpty(HKCU, 'Software\{#App}');
  RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Classes\{#App}.Link');
end;

{ Abrir com o Windows, ligado nas configuracoes do Telona. }
procedure RemoveStartup;
var
  Command: String;
begin
  if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#App}', Command) and
    (Pos(Lowercase(ExpandConstant('{app}\')), Lowercase(Command)) > 0) then
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#App}');
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Data: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    RemoveFirewallRules;
    RemoveLinksRegistration;
    RemoveStartup;
  end;
  if CurUninstallStep <> usPostUninstall then Exit;
  Data := ExpandConstant('{localappdata}\Telona');
  if DirExists(Data) and (SuppressibleMsgBox(CustomMessage('DeleteData'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES) then
    DelTree(Data, True, True, True);
end;
