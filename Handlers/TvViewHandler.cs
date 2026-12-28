using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.Web.WebView2.Core;
using Grid = Microsoft.UI.Xaml.Controls.Grid;
using WebView2 = Microsoft.UI.Xaml.Controls.WebView2;

namespace Telona;

/// <summary>
/// Implementa o <see cref="TvView"/> com o WebView2 nativo do Windows. Ele fica dentro de um Grid porque,
/// se o navegador cair, o controle não serve mais e precisa ser trocado por outro.
/// </summary>
public class TvViewHandler() : ViewHandler<TvView, Grid>(TvMapper, TvCommands)
{
    public static readonly IPropertyMapper<TvView, TvViewHandler> TvMapper = new PropertyMapper<TvView, TvViewHandler>(ViewMapper)
    {
        [nameof(TvView.IsActive)] = (handler, view) => { if (view.IsActive) handler.Start(); },
    };

    public static readonly CommandMapper<TvView, TvViewHandler> TvCommands = new(ViewCommandMapper)
    {
        [nameof(ITvPlayer.GoToTv)] = (handler, _, query) => handler.GoToTv((string?)query),
        [nameof(ITvPlayer.OpenLink)] = (handler, _, query) => handler.OpenLink((string)query!),
        [nameof(ITvPlayer.Pause)] = (handler, _, _) => handler.SendMedia("pause", null),
        [nameof(ITvPlayer.ShowToast)] = (handler, _, text) => handler._messages?.SendToast((string)text!),
        [nameof(ITvPlayer.ApplySettings)] = (handler, _, _) => handler.ApplySettings(),
        [nameof(ITvPlayer.SetOverlayOpen)] = (handler, _, open) => handler.SetOverlayOpen((bool)open!),
        [nameof(ITvPlayer.SetStopAtEnd)] = (handler, _, on) => handler.SetStopAtEnd((bool)on!),
        [nameof(ITvPlayer.FocusTv)] = (handler, _, _) => handler.FocusTv(),
    };

    private const string TvUrl = "https://www.youtube.com/tv";

    // youtube.com/tv só entrega a interface de TV para navegadores que se identificam como TV.
    // Com "Cobalt" o YouTube libera 1080p60; com Tizen/webOS os testes ficaram limitados a 720p30.
    private const string TvUserAgent =
        "Mozilla/5.0 (PS4; Leanback Shell) Cobalt/26.lts.0-qa; compatible; Telona/0.1";

    private readonly AudioIdentity _audio = new();
    private bool _started;
    private PageMessages? _messages; // null até o navegador estar pronto
    private bool _showingBlank; // o YouTube não abriu: página vazia, só com o inject.js, que lê o controle
    private bool _overlayOpen;
    private string? _pendingQuery; // pedido do celular que chegou antes de o navegador estar pronto

    private string? _scriptId; // inject.js, posto em cada página aberta

    private bool _pageLoaded;
    private string? _link; // último link pedido
    private bool _linkWaiting; // ainda não entregue à página

    private string? _language; // o do YouTube na página aberta

    private bool _stopAtEnd;

    private WebView2? _web;
    private CoreWebView2? _core; // null enquanto não houver navegador
    private MediaCard? _media;
    private BackgroundPad? _pad;

    private string _page = ""; // parte do endereço depois do #, que diz qual tela ou vídeo está aberto
    private readonly CrashGuard _crashes = new(TimeProvider.System);
    private bool _recovering;
    private bool _checkingStuck;
    private bool _recovered; // avisar quando a página voltar

    protected override Grid CreatePlatformView() => new() { Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black) };

    private DialServer Dial => MauiContext!.Services.GetRequiredService<DialServer>();

    private async void Start()
    {
        if (_started) return;
        _started = true;
        try { await OpenBrowserAsync(); GoToTv(_pendingQuery); FocusTv(); }
        catch (Exception ex) { await FailAsync(ex); }
    }

    private async Task FailAsync(Exception ex)
    {
        Log.Error("WebView2 não iniciado", ex);
        if (VirtualView?.Window?.Page is { } page)
            await page.DisplayAlertAsync("Telona", Texts.Error_WebView2 + "\n\n" + ex.Message, Texts.Common_Close);
        VirtualView?.ExitCommand?.Execute(null);
    }

    protected override void DisconnectHandler(Grid platformView)
    {
        _pad?.Dispose();
        CloseBrowser();
        _audio.Dispose();
        base.DisconnectHandler(platformView);
    }

    private void CloseBrowser()
    {
        _messages = null;
        _core = null;
        try { _web?.Close(); }
        catch (COMException) { } // o processo já não existe
        _web = null;
        _scriptId = null;
        PlatformView?.Children.Clear();
    }

    private async Task OpenBrowserAsync()
    {
        var web = _web = new WebView2 { DefaultBackgroundColor = Microsoft.UI.Colors.Black };
        PlatformView.Children.Add(web);
        var env = await CoreWebView2Environment.CreateWithOptionsAsync(null, Path.Combine(AppPaths.Data, "WebView2"),
            new CoreWebView2EnvironmentOptions
            {
                // HardwareMediaKeyHandling: cartão e teclas de mídia do WebView2; quem cuida disso é o MediaCard.
                AdditionalBrowserArguments = "--autoplay-policy=no-user-gesture-required --disable-features=HardwareMediaKeyHandling",
            });
        await web.EnsureCoreWebView2Async(env);

        var core = web.CoreWebView2;
        var s = core.Settings;
        s.UserAgent = TvUserAgent;
        s.AreDefaultContextMenusEnabled = false;
        s.AreBrowserAcceleratorKeysEnabled = false;
        s.IsStatusBarEnabled = false;
        s.IsZoomControlEnabled = false;
        s.IsBuiltInErrorPageEnabled = false;
#if !DEBUG
        s.AreDevToolsEnabled = false;
#endif

        void UpdateAudio()
        {
            try { _audio.SetProcesses(env.GetProcessInfos().Select(p => p.ProcessId)); }
            catch (COMException) { } // o navegador caiu
        }
        env.ProcessInfosChanged += (_, _) => UpdateAudio();
        UpdateAudio();
        core.IsDocumentPlayingAudioChanged += (_, _) => _audio.ApplyNow();

        core.WindowCloseRequested += (_, _) => VirtualView?.ExitCommand?.Execute(null); // opção "Sair" do próprio YouTube
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.NavigationStarting += OnNavigationStarting;
        core.NavigationCompleted += OnNavigationCompleted;
        core.WebMessageReceived += OnWebMessage;
        core.SourceChanged += (_, _) => _page = Uri.TryCreate(core.Source, UriKind.Absolute, out var u) ? u.Fragment : "";
        core.ProcessFailed += (_, e) => { if (web == _web) OnProcessFailed(e); }; // um navegador já trocado não importa
        core.AddWebResourceRequestedFilter(DialServer.DialDataUrl + "*", CoreWebView2WebResourceContext.All);
        core.WebResourceRequested += OnDialData;

        await AddScriptAsync(core);

        var window = (Microsoft.UI.Xaml.Window)VirtualView.Window.Handler!.PlatformView!;
        _media ??= new MediaCard(WinRT.Interop.WindowNative.GetWindowHandle(window),
            (name, value) => PlatformView?.DispatcherQueue.TryEnqueue(() => SendMedia(name, value)));

        _pad ??= new BackgroundPad(state => PlatformView?.DispatcherQueue.TryEnqueue(() => SendPad(state)));

        _core = core;
        _messages = new PageMessages(core, VirtualView, _media);
        _messages.LinkFailed += () => { Log.Info("A página não abriu o link; tentando pelo endereço"); GoToTv(_link); };
        Log.Info("WebView2 " + env.BrowserVersionString);
    }

    private void SendPad(PadState? state)
    {
        try { _messages?.SendPad(state); }
        catch (COMException) { } // o navegador caiu ou o app está fechando
    }

    private async Task AddScriptAsync(CoreWebView2 core)
    {
        var old = _scriptId;
        _scriptId = await core.AddScriptToExecuteOnDocumentCreatedAsync(Resource("inject.js")
            .Replace("\"__CONFIG__\"", JsonSerializer.Serialize(PageConfig.Current)));
        if (old is not null) core.RemoveScriptToExecuteOnDocumentCreated(old);
    }

    /// <summary>Leva as escolhas das configurações à página aberta e às próximas.</summary>
    private async void ApplySettings()
    {
        if (_messages is not { } messages || _core is not { } core) return;
        try
        {
            messages.SendConfig();
            await AddScriptAsync(core);
        }
        catch (COMException) { } // o app está fechando
    }

    private void SetOverlayOpen(bool open)
    {
        _overlayOpen = open;
        _messages?.SendOverlayOpen(open);
        if (!open && _pageLoaded && _language != Lang.YouTubeCode) ReloadInNewLanguage();
    }

    /// <summary>
    /// O YouTube só troca de idioma ao recarregar. Por isso espera as configurações fecharem, e o vídeo aberto volta de onde estava.
    /// </summary>
    private async void ReloadInNewLanguage()
    {
        if (_core is not { } core) return;
        try
        {
            var time = await core.ExecuteScriptAsync("Math.floor(document.querySelector('.html5-video-player')?.getCurrentTime?.() || 0)");
            KeepVideo(time);
            GoToTv();
        }
        catch (COMException) { } // o app está fechando
    }

    /// <summary>Se há um vídeo aberto, a próxima página o abre de onde ele estava.</summary>
    private void KeepVideo(string time)
    {
        const string watch = "#/watch?";
        if (!_page.StartsWith(watch, StringComparison.Ordinal)) return;
        var parts = _page[watch.Length..].Split('&').Where(p => p.StartsWith("v=") || p.StartsWith("list="));
        _link = string.Join('&', parts.Append("t=" + time));
        _pageLoaded = false; // o link é para a página nova
        _linkWaiting = true;
    }

    private void SetStopAtEnd(bool on)
    {
        _stopAtEnd = on;
        _messages?.SendStopAtEnd(on);
    }

    // Os processos auxiliares (placa de vídeo, áudio, rede) o próprio navegador reabre.
    private void OnProcessFailed(CoreWebView2ProcessFailedEventArgs e)
    {
        var kind = e.ProcessFailedKind;
        Log.Error($"Processo do WebView2 falhou: {kind}, {e.Reason}, código {e.ExitCode}");
        if (kind == CoreWebView2ProcessFailedKind.RenderProcessUnresponsive) { RecoverIfStuckAsync(); return; }
        var newBrowser = kind == CoreWebView2ProcessFailedKind.BrowserProcessExited;
        if (kind != CoreWebView2ProcessFailedKind.RenderProcessExited && !newBrowser) return;
        // Fora do evento, porque o controle que o avisou pode ser fechado.
        PlatformView?.DispatcherQueue.TryEnqueue(() => RecoverAsync(newBrowser));
    }

    /// <summary>Uma demora passageira não justifica reabrir: só se a página seguir sem responder por mais um tempo.</summary>
    private async void RecoverIfStuckAsync()
    {
        if (_checkingStuck || _core is not { } core) return;
        _checkingStuck = true;
        try
        {
            var web = _web;
            var answer = core.ExecuteScriptAsync("1").AsTask();
            if (await Task.WhenAny(answer, Task.Delay(TimeSpan.FromSeconds(10))) == answer || web != _web) return;
            Log.Error("A página não voltou a responder");
            RecoverAsync(newBrowser: true); // uma página travada não aceitaria ir para outro endereço
        }
        catch (COMException) { } // o navegador caiu ou o app está fechando
        finally { _checkingStuck = false; }
    }

    /// <summary>Reabre o YouTube no mesmo vídeo. Se ele cair várias vezes seguidas, para e oferece tentar de novo.</summary>
    private async void RecoverAsync(bool newBrowser)
    {
        if (_recovering || _messages is null) return;
        _recovering = true;
        try
        {
            var retry = _crashes.CanRetry();
            KeepVideo(((int)_messages.VideoTime).ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (newBrowser)
            {
                CloseBrowser();
                await OpenBrowserAsync();
            }
            if (retry) { _recovered = true; GoToTv(); }
            else { Log.Error("Quedas seguidas; à espera de nova tentativa"); ShowFailure(); }
            FocusTv();
        }
        catch (Exception ex) { await FailAsync(ex); }
        finally { _recovering = false; }
    }

    private void FocusTv() => _web?.Focus(FocusState.Programmatic);

    private void GoToTv(string? query = null)
    {
        if (_messages is null || _core is null) { _pendingQuery = query; return; }
        var url = $"{TvUrl}?additionalDataUrl={Uri.EscapeDataString(DialServer.DialDataUrl)}";
        _language = Lang.YouTubeCode;
        if (_language is not null) url += "&hl=" + _language;
        if (!string.IsNullOrEmpty(query)) url += "&" + query;
        _core.Navigate(url);
    }

    /// <summary>
    /// Abre um link dentro da página já carregada (inject.js). Com o vídeo no endereço, o YouTube recomeçaria
    /// e perguntaria de novo quem está assistindo.
    /// </summary>
    private void OpenLink(string query)
    {
        _link = query;
        _linkWaiting = true;
        SendLink();
    }

    private void SendLink()
    {
        if (!_linkWaiting || !_pageLoaded || _messages is null) return;
        _linkWaiting = false;
        _messages.SendLink(_link);
    }

    private void SendMedia(string name, double? value)
    {
        if (!_showingBlank) _messages?.SendMedia(name, value);
    }

    private static bool IsYouTube(string? uri) =>
        Uri.TryCreate(uri, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps &&
        (u.Host == "youtube.com" || u.Host.EndsWith(".youtube.com", StringComparison.Ordinal));

    private void OnNavigationStarting(CoreWebView2 sender, CoreWebView2NavigationStartingEventArgs e)
    {
        // O app é exclusivo do YouTube: qualquer outro destino é bloqueado.
        if (IsYouTube(e.Uri)) _showingBlank = false;
        else if (!_showingBlank) e.Cancel = true;
        if (!e.Cancel) _pageLoaded = false;
    }

    private void OnNavigationCompleted(CoreWebView2 sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (e.IsSuccess)
        {
            if (!_showingBlank)
            {
                _pageLoaded = true;
                VirtualView?.PageLoadedCommand?.Execute(null);
                SendLink();
            }
            _messages?.SendOverlayOpen(_overlayOpen); // a página nova não sabe
            _messages?.SendStopAtEnd(_stopAtEnd);
            if (_recovered && !_showingBlank) { _recovered = false; _messages?.SendToast(Texts.Page_Recovered); }
        }
        else if (!_showingBlank && e.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
        {
            Log.Error("O YouTube não abriu: " + e.WebErrorStatus);
            ShowFailure();
        }
    }

    private void ShowFailure()
    {
        _showingBlank = true;
        _core?.NavigateToString("<!doctype html><title>Telona</title><body style=\"background:#000\">");
        VirtualView?.LoadFailedCommand?.Execute(null);
    }

    private async void OnWebMessage(CoreWebView2 sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!_showingBlank && !IsYouTube(e.Source)) return;
        if (_messages is { } messages) await messages.ReceiveAsync(e.WebMessageAsJson);
    }

    // A página publica aqui o identificador da "tela", que o celular usa para reconectar.
    private void OnDialData(CoreWebView2 sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        if (e.Request.Method == "POST" && e.Request.Content is { } content)
        {
            using var reader = new StreamReader(content.AsStreamForRead(), Encoding.UTF8);
            Dial.SetAdditionalData(reader.ReadToEnd());
        }
        e.Response = sender.Environment.CreateWebResourceResponse(null, 200, "OK",
            "Access-Control-Allow-Origin: https://www.youtube.com\r\n" +
            "Access-Control-Allow-Headers: Content-Type\r\nAccess-Control-Allow-Methods: POST, OPTIONS");
    }

    private static string Resource(string name)
    {
        using var reader = new StreamReader(typeof(TvViewHandler).Assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd();
    }
}
