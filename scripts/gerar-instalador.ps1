# Gera instalador\saida\Telona-<versao>-instalador.exe
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot
$versao = ([xml](Get-Content "$raiz\Telona.csproj")).SelectSingleNode('//ApplicationDisplayVersion').InnerText
$origem = "$raiz\obj\instalador\app"
$inno = "$raiz\obj\innosetup-6.7.3"

# Compilador do Inno Setup: baixado do NuGet para a pasta obj, sem instalar nada no Windows.
if (-not (Test-Path "$inno\tools\ISCC.exe")) {
    $ProgressPreference = 'SilentlyContinue'
    New-Item -ItemType Directory -Force $inno | Out-Null
    Invoke-WebRequest -UseBasicParsing 'https://api.nuget.org/v3-flatcontainer/tools.innosetup/6.7.3/tools.innosetup.6.7.3.nupkg' -OutFile "$inno.zip"
    Expand-Archive "$inno.zip" $inno -Force
}
$assinatura = Get-AuthenticodeSignature "$inno\tools\ISCC.exe"
if ($assinatura.Status -ne 'Valid') { throw "ISCC.exe sem assinatura valida: $($assinatura.Status)" }

if (Test-Path $origem) { Remove-Item $origem -Recurse -Force }
# .NET embutido: quem instala nao precisa ter nada antes.
dotnet publish "$raiz\Telona.csproj" -c Release --self-contained true -o $origem
if ($LASTEXITCODE) { throw 'Falha ao publicar o app.' }

$icone = Get-ChildItem "$raiz\obj\Release" -Recurse -Filter appicon.ico | Select-Object -First 1 -ExpandProperty FullName
& "$inno\tools\ISCC.exe" /Qp "/DVersao=$versao" "/DOrigem=$origem" "/DIcone=$icone" "$raiz\instalador\Telona.iss"
if ($LASTEXITCODE) { throw 'Falha ao gerar o instalador.' }
Get-Item "$raiz\instalador\saida\Telona-$versao-instalador.exe"
