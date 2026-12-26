# Telona

Aplicativo de Windows que abre a interface de TV do YouTube (`youtube.com/tv`) em tela cheia e
permite controlá-la com joystick, celular ou teclado.

> **Aviso:** projeto independente e gratuito, sem vínculo, patrocínio ou aprovação do YouTube ou do Google.
> YouTube é marca registrada do Google LLC, citada aqui apenas para descrever o que o app abre.
>
> - O Telona abre o site oficial, com o player e os anúncios do próprio YouTube. Ele não bloqueia anúncios,
>   não baixa vídeos e não libera recursos pagos.
> - Para receber a interface de TV, o app se identifica como um aparelho de TV e adiciona um script à página
>   para o controle, o mouse e o teclado. Isso pode contrariar os Termos de Serviço do YouTube, que pode mudar
>   ou bloquear esse acesso a qualquer momento.
> - Use por sua conta e risco. O software é fornecido sem garantia, conforme a [licença](LICENSE).

## Usar

Feito em .NET MAUI, somente para Windows.

Requisitos: Windows 10/11, .NET 11 Runtime e WebView2 (já vem no Windows 11).

```powershell
dotnet publish -c Release -o publish
.\publish\Telona.exe            # tela cheia
.\publish\Telona.exe --janela   # em janela
```

Para levar a outro PC, copie a pasta `publish` inteira.

O login é feito como numa TV: pelo QR code ou código mostrado na tela.

| Ação | Controle (Xbox / PlayStation) | Teclado | Mouse |
|---|---|---|---|
| Navegar | Direcional ou analógico esquerdo | Setas | Roda; Shift + roda na fileira |
| Selecionar (segurar: opções) | A / X | Enter | Clique |
| Voltar | B / Círculo | Esc ou Backspace | Botão direito |
| Pausar / reproduzir | X / Quadrado | Espaço ou K | Clique no vídeo |
| Retroceder, avançar | LB, RB / L1, R1 | Setas, com o vídeo tocando | Clique na barra de progresso |
| Volume do Windows, mudo | LT, RT / L2, R2 | +, - e M | |
| Tela cheia / janela | View / Share | F ou F11 | Botão no canto superior direito |
| Ajuda | Start / Options | F1 | Botão no canto superior direito |
| Sair | X dentro da ajuda | F4 dentro da ajuda | Botão no canto superior direito |

Os botões do mouse aparecem no canto da tela quando ele se move. Na busca, letras e Backspace vão para o texto.

## Celular

1. **Automático:** com PC e celular na mesma rede, toque em Transmitir no app do YouTube e escolha
   "Telona (nome do PC)".
2. **Código da TV:** no Telona, Configurações > Vincular com o código da TV; no celular, Transmitir >
   Vincular com o código da TV. Não depende da rede local nem do firewall.

Se o PC não aparecer na lista, o firewall do Windows provavelmente está bloqueando. Depois de publicar,
execute `liberar-firewall.ps1` como administrador: ele libera só o Telona e só para a rede local.

## Instalador

```powershell
powershell -ExecutionPolicy Bypass -File .\gerar-instalador.ps1
```

Gera `instalador\saida\Telona-<versão>-instalador.exe`, com o .NET embutido. A versão vem de `ApplicationDisplayVersion`
em `Telona.csproj`: aumente-a a cada entrega. Instalar por cima atualiza e mantém o login. Na primeira execução, o script
baixa o compilador do Inno Setup para `obj`, sem instalá-lo. O instalador não tem assinatura digital, então o Windows avisa ao abrir.

## Código

- `MainWindow.cs`: janela, tela cheia e ligação entre a TV e o celular.
- `TvView.cs` / `TvViewHandler.cs`: controle MAUI sobre o WebView2 nativo, envio de teclas e navegação restrita ao YouTube.
- `Platforms/Windows/App.xaml.cs`: instância única.
- `Web/inject.js`: leitura do controle, mouse, atalhos do teclado, painel de ajuda, avisos.
- `DialServer.cs`: descoberta (SSDP, UDP 1900) e pareamento com o celular (DIAL, TCP 47321).

Os dados (login, cookies) ficam em `%LOCALAPPDATA%\Telona`.

## Licença

[MIT](LICENSE). Vale para o código do Telona, não para o YouTube nem para o conteúdo exibido nele.
