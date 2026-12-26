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

[InstallDelete]
; Ao atualizar, evita sobras de arquivos da versao anterior.
Type: filesandordirs; Name: "{app}\programa"

[Files]
Source: "{#Origem}\*"; DestDir: "{app}\programa"; Excludes: "*.pdb,Microsoft.Web.WebView2*.xml"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#App}"; Filename: "{app}\programa\Telona.exe"
Name: "{autodesktop}\{#App}"; Filename: "{app}\programa\Telona.exe"; Tasks: desktopicon

[Run]
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=all program=""{app}\programa\Telona.exe"""; Flags: runhidden; Check: IsAdminInstallMode
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#Regra} TCP"" dir=in action=allow program=""{app}\programa\Telona.exe"" protocol=TCP localport={#Porta} remoteip=LocalSubnet profile=any"; Flags: runhidden; Tasks: celular
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#Regra} UDP"" dir=in action=allow program=""{app}\programa\Telona.exe"" protocol=UDP localport=1900 remoteip=LocalSubnet profile=any"; Flags: runhidden; Tasks: celular
Filename: "{app}\programa\Telona.exe"; Description: "{cm:LaunchProgram,{#App}}"; Flags: nowait postinstall skipifsilent runasoriginaluser

[UninstallRun]
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=all program=""{app}\programa\Telona.exe"""; Flags: runhidden; RunOnceId: "firewall"; Check: IsAdminInstallMode

[Code]
const
  WebView2Key = 'Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';
  WebView2Url = 'https://go.microsoft.com/fwlink/p/?LinkId=2124703';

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
