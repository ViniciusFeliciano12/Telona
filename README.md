# Telona

[English](README.en.md) · [Página do Telona](https://viniciusfeliciano12.github.io/Telona/)

Aplicativo de Windows que abre a interface de TV do YouTube (`youtube.com/tv`) em tela cheia e
permite controlá-la com joystick, celular ou teclado. O app e o instalador seguem o idioma do Windows: português,
espanhol ou, nos demais, inglês. No app, dá para trocar o idioma nas [configurações](#configurações).

![Busca na interface de TV, aberta no Telona](docs/navegar.jpg)

| Compartilhar: aponte a câmera e veja o vídeo no celular | Ajuda, com todos os controles |
|---|---|
| ![QR code para abrir o vídeo no celular](docs/compartilhar.jpg) | ![Tela de ajuda do Telona](docs/ajuda.jpg) |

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
3. Siga as etapas. O Telona é instalado só para o seu usuário, sem permissão de administrador. Ela só é pedida se você
   marcar a opção do celular, que cria uma regra no firewall, ou se for preciso remover uma versão antiga.

Até a 0.2.1, o Telona era instalado para todos os usuários. Ao abrir o instalador novo, ele oferece remover a cópia antiga e
mantém o login. Se você só atualizar pelo app, a instalação continua para todos e o Windows pede permissão a cada versão.

Requer Windows 10 (1809 ou mais novo) ou 11, 64 bits. O .NET já vem no instalador, que também baixa o WebView2 se faltar.

### Atualizações

Ao abrir, o Telona procura uma versão nova no GitHub. Se houver, ele baixa, confere o SHA-256 e
instala em segundo plano, com o progresso na própria tela de abertura, e reabre já atualizado. Sem internet, com "Agora não"
ou se algo falhar, ele abre a versão atual e tenta de novo na próxima vez.

Para abrir sem essa busca, desative as atualizações automáticas nas [configurações](#configurações) (F2). O Telona
passa a ir direto para a TV até você ativá-las de novo. "Buscar atualização", na mesma tela, procura e instala uma versão nova na
hora, com a busca automática ligada ou não.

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
| Configurações | A / X dentro da ajuda | F2 | Botão no canto superior direito |
| Sair | X dentro da ajuda | F4 dentro da ajuda | Botão no canto superior direito |

Estas são as funções padrão do controle; várias podem ser trocadas nas [configurações](#configurações).

Os botões do mouse aparecem no canto da tela quando ele se move. Na busca, letras e Backspace vão para o texto.

## Configurações

Abra com F2, com A / X dentro da ajuda ou pelo botão do mouse. Use as setas para escolher, A ou Enter para mudar e B ou Esc para
fechar. LB e RB (ou PgUp e PgDn) trocam de aba. As mudanças valem na hora.

![Tela de configurações do Telona](docs/configuracoes.jpg)

- **Versão** instalada, no alto da tela.
- **Timer para dormir:** 30, 60 ou 90 minutos, ou no fim do vídeo. Ao terminar, pausa ou fecha o Telona; nos de minutos, um aviso
  aparece um minuto antes. Vale até o app fechar.
- **Monitor:** onde o Telona abre: o que o Windows escolher (padrão), o último usado ou um específico.
- **Controle:** a função de X, Y, LB, RB, LT, RT e View, e a sensibilidade do analógico. Direcional, A, B e Start são fixos.
- **Usar o controle em segundo plano:** desligado (padrão), o controle só vale com o Telona em uso. Ligado, ele comanda o Telona mesmo com
  outro programa em uso, para deixar o YouTube em outra tela. Num jogo, os dois respondem ao mesmo controle.
  Vale para controles de Xbox e os que o Windows vê como um, como os de PlayStation com o DS4Windows.
- **Abrir com o Windows:** só no Telona instalado.
- **Registro de erros:** abre a pasta com o registro, que fica só no seu PC. Ele não guarda buscas, títulos nem endereços de vídeos.
- **Atualizações:** ligar ou desligar a busca ao abrir, ou buscar agora. Só o Telona instalado se atualiza.
- **Links do YouTube:** abrir no Telona os links clicados no Windows, ou voltar ao navegador. Veja
  [como funciona](#por-qualquer-link-clicado-no-windows-experimental).
- **Notificações na tela cheia:** silenciadas (padrão), porque o Windows ativa o Não perturbe com um app em tela cheia
  (só com ele em uso no monitor principal), ou permitidas, para continuarem aparecendo com o Telona em uso.
- **Tema:** noturno (padrão), claro ou igual ao Windows. Vale para as telas do Telona: abertura, configurações, ajuda,
  compartilhar e avisos. A interface de TV do YouTube não tem modo claro.
- **Idioma:** igual ao Windows (padrão), português, inglês ou espanhol. Vale para o Telona e para a interface do
  YouTube, que recarrega ao fechar as configurações; um vídeo aberto volta de onde estava.

## Na Steam

Para abrir o Telona pelo Big Picture, adicione-o na Steam em **Adicionar jogo** > **Adicionar um jogo não Steam**, abra-o uma vez e
reinicie a Steam. O Telona acrescenta capa, fundo e logotipo ao atalho, sem trocar imagens que você já tenha escolhido.

## Compartilhar

Com um vídeo selecionado ou aberto, Y / Triângulo ou C copia o link e mostra um QR code para abri-lo no celular.

## Abrir links do YouTube no Telona

Para um vídeo que você achou no Reddit, no WhatsApp ou em outro lugar, há três caminhos. Os dois primeiros não mudam
nenhum app padrão.

### Pelo celular

Abra o link no app do YouTube, toque em Transmitir e escolha "Telona (nome do PC)". Veja [Celular](#celular).

### Por um favorito no navegador do PC

1. No navegador, crie um favorito chamado "Abrir no Telona" e, no lugar do endereço, cole:

   ```
   javascript:void(location.href='telona:'+location.href)
   ```

2. Com a página do vídeo aberta no YouTube, clique no favorito e autorize o navegador a abrir o Telona.

O favorito só abre vídeos, Shorts, lives e playlists do YouTube; em outras páginas, não faz nada. Requer o Telona instalado
pelo instalador.

### Por qualquer link clicado no Windows (experimental)

Vem desativado. O Windows não permite escolher um app só para os links do YouTube, então o Telona precisa virar o app padrão
de **todos** os links: ele abre os do YouTube e repassa os demais ao navegador que era o padrão. Se esse navegador
não existir mais, usa outro que esteja instalado.

1. No Telona, abra as [configurações](#configurações) (F2), confira qual navegador receberá os outros links e escolha "Ativar no Windows".
   Não é preciso ter marcado a opção no instalador.
2. Na tela do Windows, escolha o Telona para HTTP e HTTPS.

Os outros links seguem para o navegador sem alteração; o Telona não os guarda nem envia a lugar nenhum.

Vale para links clicados em outros programas (WhatsApp, Discord, e-mail). Um link clicado dentro do navegador continua nele.

**Para desfazer:** nas configurações (F2), escolha "Restaurar navegador padrão" e, na tela do Windows, em "Definir padrão". O Windows
não deixa um app fazer essa troca sozinho. No Windows 10, escolha o navegador na lista que se abre. Faça isso antes de
desinstalar o Telona.

## Celular

1. **Automático:** com PC e celular na mesma rede, toque em Transmitir no app do YouTube e escolha
   "Telona (nome do PC)".
2. **Código da TV:** no Telona, Configurações > Vincular com o código da TV; no celular, Transmitir >
   Vincular com o código da TV. Não depende da rede local nem do firewall.

O modo automático precisa de uma liberação no firewall, só para o Telona e só para a rede local. Se você não marcou a opção no
instalador, abra a ajuda (F1) e escolha "Liberar celular" (RB / R1, F7 ou clique). O Windows pede permissão de administrador
uma única vez. Sem a liberação, o Telona nem abre as portas.

### Portas e firewall

O instalador (com a opção do celular marcada), o botão "Liberar celular" da ajuda e o `scripts/liberar-firewall.ps1` criam só estas
duas regras, ambas de entrada:

| Regra | Porta | Para quê |
|---|---|---|
| Telona (celular) TCP | TCP 47321 | DIAL: o celular lê o nome da TV e envia o código de pareamento |
| Telona (celular) UDP | UDP 1900 | SSDP: resposta à busca do celular (grupo multicast 239.255.255.250) |

- Valem só para o `Telona.exe` e para endereços da rede local (`LocalSubnet`), em todos os perfis de rede, inclusive o público.
- O Telona só escuta nessas portas enquanto está aberto. Não usa UPnP para abrir portas no roteador.
- O DIAL não tem senha, como nas smart TVs: qualquer aparelho da rede local pode abrir ou parar um vídeo. Pedidos vindos
  de sites são recusados.
- Antes de criar as regras, são removidas as que já existem para o mesmo `Telona.exe`, porque um bloqueio antigo do Windows
  venceria a liberação. Desinstalar o Telona também remove as regras, com permissão de administrador.

Para conferir, no PowerShell como administrador:

```powershell
Get-NetFirewallRule -DisplayName 'Telona (celular)*' | Get-NetFirewallPortFilter
```

## Desenvolvimento

Feito em .NET MAUI, somente para Windows. Requer o SDK do .NET 11 com a carga de trabalho `maui-windows`.

```powershell
dotnet publish -c Release -o publish
.\publish\Telona.exe --janela
```

Essa cópia não se atualiza sozinha nem se oferece para abrir links. Para liberar o celular no firewall para ela, execute
`scripts/liberar-firewall.ps1` como administrador.

### Publicar uma versão

1. Aumente `ApplicationDisplayVersion` em `Telona.csproj`.
2. Para testar antes, gere `instalador\saida\Telona-<versão>-instalador.exe`:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\gerar-instalador.ps1
   ```

   Na primeira execução, o script baixa o compilador do Inno Setup para `obj`, sem instalá-lo.
3. Envie a tag `v<versão>` (ex.: `v0.6.0`). O GitHub gera o instalador e deixa um rascunho de release com ele; revise e publique.
   Sem usar a tag assim, crie o release à mão e anexe o instalador, sem mudar o nome.
   Os apps instalados passam a oferecer essa versão. Rascunhos e pré-lançamentos são ignorados.

### Código

O app segue o padrão MVVM, com telas em XAML, [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/)
e injeção de dependência. Para entender o fluxo, comece por `ViewModels/MainViewModel.cs`: ele decide a ordem de abertura e o
que fazer com cada pedido da TV.

A TV é uma página web dentro do WebView2, então os pedidos passam por estas etapas:

- **Do app para a página:** serviço ou ViewModel → `ITvPlayer` → `TvView` → `TvViewHandler` → `PageMessages` → `inject.js`
- **Da página para o app:** `inject.js` → `PageMessages` → comando do `TvView` → `MainViewModel`. O que não depende do resto do
  app, como teclas, volume e QR code, o `PageMessages` resolve sozinho.

A página lê o controle e por isso fica sempre com o foco. Com a ajuda, as configurações ou o aviso de falta de conexão abertos, ela
repassa as teclas ao `MainViewModel`, que as entrega à tela da frente.

| Pasta | Conteúdo |
|---|---|
| Raiz | `App.xaml` (cores e estilos das telas), `MauiProgram` (montagem do app) e `MauiProgramExtensions` (registros na injeção de dependência) |
| `Views` | `MainWindow` (janela), `MainPage`, `LauncherView` (abertura), `HelpView`, `SettingsView` e `OfflineView` (telas em XAML), `SettingRow`, `OptionGroup`, `SettingOption` e `ButtonActionMenu` (linhas e opções das configurações), `KeyText` (texto com os botões do controle em ícones), `TextExtension` (textos do app no XAML), `OverlayView` (base das telas por cima da TV) e `TvView` (controle que mostra a TV) |
| `ViewModels` | `MainViewModel` (ordem de abertura e pedidos da TV), `LauncherViewModel` (estado da tela de abertura), `HelpViewModel` (ajuda), `SettingsViewModel` (configurações), `OfflineViewModel` (falta de conexão) e `OverlayViewModel` (base dos três últimos) |
| `Handlers` | `TvViewHandler` (o `TvView` no Windows: WebView2 e navegação restrita ao YouTube), `PageMessages` (mensagens trocadas com a página) e `TvKeys` (envio de teclas) |
| `Web` | `inject.js` (controle, mouse, atalhos, painel de compartilhar, avisos e estado do vídeo) |
| `Resources/Strings` | Textos do app, um `.resx` por idioma: `Texts.resx` (inglês, usado também nos idiomas sem tradução), `Texts.pt.resx` e `Texts.es.resx`. A classe `Texts` é gerada na compilação; `PageTexts`, em `Handlers`, leva à página os que aparecem nela. Um botão do controle entra no texto como `[A]` ou `[LB]` |
| `Resources/Images/Controle` | Ícones dos botões do controle, um `btn_<nome>.svg` por botão |
| `Resources/Steam` | Artes para a biblioteca da Steam: os SVG e os PNG gerados deles |
| `Celular` | `DialServer` (descoberta e pareamento, DIAL), `Firewall` (regras criadas a pedido) e `PhoneControl` (liga o servidor e atende os pedidos do celular) |
| `Links` | `Links` (leitura dos links do YouTube), `Browser` (repasse dos demais ao navegador) e `ShareCode` (link e QR code para compartilhar) |
| `Sistema` | `Updater`, `Release` e `UpdateFlow` (atualização pelo GitHub e suas etapas), `ITvPlayer` / `TvPlayer` (pedidos do app à TV), `IAppWindow` / `AppWindow` (tela cheia, notificações nela e vinda para a frente), `AppSettings` (escolhas do usuário), `ControllerMap` (botões do controle), `BackgroundPad` e `PadState` (controle com outro programa em uso), `SleepTimer` (timer para dormir), `Monitors` (monitores ligados), `Startup` (abrir com o Windows), `Steam` e `SteamArt` (capa, fundo e logotipo na Steam), `CrashGuard` (limite de reaberturas quando o WebView2 cai), `Log` (registro de erros), `Lang` (idioma dos textos), `MediaCard` / `AudioIdentity` (cartão de mídia e mixer do Windows), `AppPaths` (pasta de dados) e `Native` (funções do Windows) |
| `Platforms/Windows` | Entrada do app, links recebidos e instância única |
| `instalador`, `scripts` | Script do Inno Setup, geração do instalador e liberação do firewall |
| `docs` | Página do Telona (GitHub Pages), em português, `en` e `es`, e os prints usados nela e neste arquivo |
| `testes` | Testes do que não depende da janela, e conferência dos textos nos três idiomas: `dotnet test testes` |
| `.github/workflows` | A cada envio, testa e compila. Uma tag `v<versão>` gera o instalador e deixa um rascunho de release, para revisar e publicar |

Os dados (login, cookies) ficam em `%LOCALAPPDATA%\Telona`.

## Licença

[MIT](LICENSE). Vale para o código do Telona, não para o YouTube nem para o conteúdo exibido nele.
