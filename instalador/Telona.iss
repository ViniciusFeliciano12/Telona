; Compilado por gerar-instalador.ps1, que informa Versao, Origem e Icone.
#define App "Telona"
#define Porta "47321"
#define Regra "Telona (celular)"

[Setup]
AppId={{2F4E9A16-83D7-4C1B-A6E2-9D50C7B1E834}
AppName={#App}
AppVersion={#Versao}
AppVerName={#App} {#Versao}
VersionInfoVersion={#Versao}
DefaultDirName={autopf}\{#App}
DisableProgramGroupPage=yes
; Administrador: necessario para a regra de firewall do controle pelo celular.
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=commandline
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
ChangesAssociations=yes
AppMutex=Local\Telona.Running
OutputDir=saida
OutputBaseFilename=Telona-{#Versao}-instalador
SetupIconFile={#Icone}
UninstallDisplayIcon={app}\Telona.exe
UninstallDisplayName={#App}
Compression=lzma2/max
SolidCompression=yes
LZMAUseSeparateProcess=yes
LZMANumBlockThreads=4
WizardStyle=modern

[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "celular"; Description: "Permitir o controle pelo celular (libera o Telona no firewall, só para a rede local)"; GroupDescription: "Celular:"; Check: IsAdminInstallMode
Name: "links"; Description: "Oferecer o Telona como app padrão de links, para abrir os do YouTube (a escolha é feita depois, no Windows)"; GroupDescription: "Experimental:"; Flags: unchecked

[InstallDelete]
; Ao atualizar, evita sobras de arquivos da versao anterior.
Type: filesandordirs; Name: "{app}\programa"

[Files]
Source: "{#Origem}\*"; DestDir: "{app}\programa"; Excludes: "*.pdb,Microsoft.Web.WebView2*.xml"; Flags: ignoreversion recursesubdirs createallsubdirs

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
Root: HKA; Subkey: "Software\Classes\Telona.Link"; ValueType: string; ValueData: "Link do YouTube"; Flags: uninsdeletekey; Tasks: links
Root: HKA; Subkey: "Software\Classes\Telona.Link"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""; Tasks: links
Root: HKA; Subkey: "Software\Classes\Telona.Link\Application"; ValueType: string; ValueName: "ApplicationName"; ValueData: "Telona"; Tasks: links
Root: HKA; Subkey: "Software\Classes\Telona.Link\DefaultIcon"; ValueType: string; ValueData: "{app}\programa\Telona.exe,0"; Tasks: links
Root: HKA; Subkey: "Software\Classes\Telona.Link\shell\open\command"; ValueType: string; ValueData: """{app}\programa\Telona.exe"" ""%1"""; Tasks: links
Root: HKA; Subkey: "Software\Telona"; Flags: uninsdeletekeyifempty; Tasks: links
Root: HKA; Subkey: "Software\Telona\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "Telona"; Flags: uninsdeletekey; Tasks: links
Root: HKA; Subkey: "Software\Telona\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "Abre os vídeos do YouTube no Telona e os outros links no navegador."; Tasks: links
Root: HKA; Subkey: "Software\Telona\Capabilities\URLAssociations"; ValueType: string; ValueName: "http"; ValueData: "Telona.Link"; Tasks: links
Root: HKA; Subkey: "Software\Telona\Capabilities\URLAssociations"; ValueType: string; ValueName: "https"; ValueData: "Telona.Link"; Tasks: links
Root: HKA; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "Telona"; ValueData: "Software\Telona\Capabilities"; Flags: uninsdeletevalue; Tasks: links

[Run]
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=all program=""{app}\programa\Telona.exe"""; Flags: runhidden; Check: IsAdminInstallMode
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#Regra} TCP"" dir=in action=allow program=""{app}\programa\Telona.exe"" protocol=TCP localport={#Porta} remoteip=LocalSubnet profile=any"; Flags: runhidden; Tasks: celular
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#Regra} UDP"" dir=in action=allow program=""{app}\programa\Telona.exe"" protocol=UDP localport=1900 remoteip=LocalSubnet profile=any"; Flags: runhidden; Tasks: celular
Filename: "{app}\programa\Telona.exe"; Description: "{cm:LaunchProgram,{#App}}"; Flags: nowait postinstall skipifsilent runasoriginaluser
; Atualizacao iniciada pelo proprio Telona: reabre sozinho, sem privilegios de administrador.
Filename: "{app}\programa\Telona.exe"; Parameters: "--atualizado"; Flags: nowait runasoriginaluser; Check: IsSelfUpdate

[UninstallRun]
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=all program=""{app}\programa\Telona.exe"""; Flags: runhidden; RunOnceId: "firewall"; Check: IsAdminInstallMode

[Code]
const
  WebView2Key = 'Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';
  WebView2Url = 'https://go.microsoft.com/fwlink/p/?LinkId=2124703';

function IsSelfUpdate: Boolean;
begin
  Result := ExpandConstant('{param:ATUALIZAR|0}') = '1';
end;

{ Avisa o Telona de que a permissao foi dada: ele fecha e a instalacao continua. }
function InitializeSetup: Boolean;
begin
  if IsSelfUpdate and (IsAdmin or not IsAdminInstallMode) then
    CreateMutex('Local\Telona.InstallerReady');
  Result := True;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  I: Integer;
begin
  Result := '';
  if not IsSelfUpdate then Exit;
  for I := 1 to 100 do
  begin
    if not CheckForMutexes('Local\Telona.Process') then Exit;
    Sleep(200);
  end;
  Result := 'O Telona não fechou a tempo. Feche-o e tente de novo.';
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
  if (CurStep <> ssPostInstall) or HasWebView2 then Exit;
  WizardForm.StatusLabel.Caption := 'Instalando o Microsoft Edge WebView2...';
  try
    DownloadTemporaryFile(WebView2Url, 'webview2.exe', '', nil);
    Exec(ExpandConstant('{tmp}\webview2.exe'), '/silent /install', '', SW_HIDE, ewWaitUntilTerminated, Code);
  except
    Log(GetExceptionMessage);
  end;
  if not HasWebView2 then
    SuppressibleMsgBox('Não foi possível instalar o Microsoft Edge WebView2, necessário para o Telona.' + #13#10 +
      'Baixe em https://developer.microsoft.com/microsoft-edge/webview2/', mbError, MB_OK, IDOK);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Data: String;
begin
  if CurUninstallStep <> usPostUninstall then Exit;
  Data := ExpandConstant('{localappdata}\Telona');
  if DirExists(Data) and (SuppressibleMsgBox('Apagar também o login e as preferências do Telona?' + #13#10 +
    'Escolha Não se pretende reinstalar.', mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES) then
    DelTree(Data, True, True, True);
end;
