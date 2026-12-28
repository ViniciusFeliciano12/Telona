# Execute como administrador. Permite que celulares da rede local encontrem o Telona.
#Requires -RunAsAdministrator
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot
$exe = Join-Path $raiz 'publish\Telona.exe'
if (-not (Test-Path $exe)) { throw "Publique o app primeiro (veja o README): $exe" }

# Quando o aviso do Windows e fechado ou recusado, ele cria regras de BLOQUEIO, que vencem
# qualquer liberacao. Remove so as regras deste executavel (incluindo execucoes anteriores).
Get-NetFirewallApplicationFilter -Program $exe -ErrorAction SilentlyContinue |
    Get-NetFirewallRule | Remove-NetFirewallRule

$common = @{ Direction = 'Inbound'; Action = 'Allow'; Program = $exe; RemoteAddress = 'LocalSubnet'; Profile = 'Any' }
New-NetFirewallRule -DisplayName 'Telona (celular) TCP' -Protocol TCP -LocalPort 47321 @common | Out-Null
New-NetFirewallRule -DisplayName 'Telona (celular) UDP' -Protocol UDP -LocalPort 1900 @common | Out-Null
'Pronto: Telona liberado apenas para a rede local.'
