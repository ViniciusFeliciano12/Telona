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

## Instalar

1. Baixe `Telona-<versão>-instalador.exe` na página do
   [último release](https://github.com/ViniciusFeliciano12/Telona/releases/latest).
2. Abra o arquivo. Se aparecer "O Windows protegeu o computador", clique em **Mais informações** > **Executar assim mesmo**:
   o aviso surge porque o instalador não tem assinatura digital.
3. Siga as etapas. A permissão de administrador serve para instalar o app e liberar no firewall o controle pelo celular,
   só para a rede local.

Requer Windows 10 (1809 ou mais novo) ou 11, 64 bits. O .NET já vem no instalador, que também baixa o WebView2 se faltar.

### Atualizações

Ao abrir, o Telona procura uma versão nova no GitHub. Se houver, ele baixa, confere o SHA-256, instala e reabre; o Windows
pede permissão de administrador nessa hora. Sem internet, com "Agora não" ou com a permissão recusada, ele abre a versão
atual e tenta de novo na próxima vez.

A versão 0.1.0 ainda não se atualiza sozinha: baixe o instalador novo e instale por cima. O login é mantido.

## Usar

O Telona abre em tela cheia. Para abrir em janela, acrescente `--janela` ao destino do atalho.

O login é feito como numa TV: pelo QR code ou código mostrado na tela.

| Ação | Controle (Xbox / PlayStation) | Teclado | Mouse |
|---|---|---|---|
| Navegar | Direcional ou analógico esquerdo | Setas | Roda; Shift + roda na fileira |
| Selecionar (segurar: opções) | A / X | Enter | Clique |
| Voltar | B / Círculo | Esc ou Backspace | Botão direito |
| Pausar / reproduzir | X / Quadrado | Espaço ou K | Clique no vídeo |
| Retroceder, avançar | LB, RB / L1, R1 | Setas, com o vídeo tocando | Clique na barra de progresso |
| Compartilhar o vídeo | Y / Triângulo | C | Botão no canto superior direito |
| Volume do Windows, mudo | LT, RT / L2, R2 | +, - e M | |
| Tela cheia / janela | View / Share | F ou F11 | Botão no canto superior direito |
| Ajuda | Start / Options | F1 | Botão no canto superior direito |
| Sair | X dentro da ajuda | F4 dentro da ajuda | Botão no canto superior direito |

Os botões do mouse aparecem no canto da tela quando ele se move. Na busca, letras e Backspace vão para o texto.

## Compartilhar

Com um vídeo selecionado ou aberto, Y / Triângulo ou C copia o link e mostra um QR code para abri-lo no celular.

## Abrir links do YouTube no Telona

O Windows não permite escolher um app só para os links do YouTube. Por isso o Telona se oferece como app padrão de todos
os links: abre os vídeos, Shorts, lives e playlists do YouTube e repassa o resto ao navegador que era o padrão.

1. No Telona instalado, abra a ajuda (F1) e clique em "Abrir links do YouTube no Telona".
2. Na tela do Windows, escolha o Telona para HTTP e HTTPS.

Vale para links clicados em outros programas (WhatsApp, Discord, e-mail). Um link clicado dentro do navegador continua nele.
Para desfazer, escolha de novo o navegador em Configurações > Aplicativos > Aplicativos padrão.

## Celular

1. **Automático:** com PC e celular na mesma rede, toque em Transmitir no app do YouTube e escolha
   "Telona (nome do PC)".
2. **Código da TV:** no Telona, Configurações > Vincular com o código da TV; no celular, Transmitir >
   Vincular com o código da TV. Não depende da rede local nem do firewall.

Se o PC não aparecer na lista, o firewall do Windows provavelmente está bloqueando. Execute o instalador de novo com a opção
"Permitir o controle pelo celular" marcada: ele refaz a liberação só para o Telona e só para a rede local.

## Desenvolvimento

Feito em .NET MAUI, somente para Windows. Requer o SDK do .NET 11 com a carga de trabalho `maui-windows`.

```powershell
dotnet publish -c Release -o publish
.\publish\Telona.exe --janela
```

Essa cópia não se atualiza sozinha nem se oferece para abrir links. Para liberar o celular no firewall para ela, execute
`liberar-firewall.ps1` como administrador.

### Publicar uma versão

1. Aumente `ApplicationDisplayVersion` em `Telona.csproj`.
2. Gere `instalador\saida\Telona-<versão>-instalador.exe`:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\gerar-instalador.ps1
   ```

   Na primeira execução, o script baixa o compilador do Inno Setup para `obj`, sem instalá-lo.
3. Crie no GitHub um release com a tag `v<versão>` (ex.: `v0.2.0`) e anexe o instalador, sem mudar o nome.
   Os apps instalados passam a oferecer essa versão. Rascunhos e pré-lançamentos são ignorados.

### Código

- `MainWindow.cs`: janela, tela cheia e ligação entre a TV e o celular.
- `LauncherView.cs` / `Updater.cs`: tela de abertura e atualização pelo GitHub.
- `TvView.cs` / `TvViewHandler.cs`: controle MAUI sobre o WebView2 nativo, envio de teclas e navegação restrita ao YouTube.
- `Platforms/Windows/Program.cs` / `App.xaml.cs`: entrada do app, links recebidos e instância única.
- `Links.cs` / `Browser.cs`: leitura dos links do YouTube e repasse dos demais ao navegador.
- `Web/inject.js`: leitura do controle, mouse, atalhos do teclado, painel de ajuda, avisos e estado do vídeo para o cartão de mídia.
- `MediaCard.cs` / `AudioIdentity.cs`: cartão e teclas de mídia, nome e ícone do Telona no mixer de volume do Windows.
- `DialServer.cs`: descoberta (SSDP, UDP 1900) e pareamento com o celular (DIAL, TCP 47321).

Os dados (login, cookies) ficam em `%LOCALAPPDATA%\Telona`.

## Licença

[MIT](LICENSE). Vale para o código do Telona, não para o YouTube nem para o conteúdo exibido nele.
