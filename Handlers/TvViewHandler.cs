using System.Text;
using System.Text.Json;
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.Web.WebView2.Core;
using WebView2 = Microsoft.UI.Xaml.Controls.WebView2;

namespace Telona;

/// <summary>Implementa o <see cref="TvView"/> com o WebView2 nativo do Windows.</summary>
public class TvViewHandler() : ViewHandler<TvView, WebView2>(TvMapper, TvCommands)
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
        [nameof(ITvPlayer.RefreshStatus)] = (handler, _, _) => handler._messages?.SendStatus(),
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
    private bool _showingOffline;
    private string? _pendingQuery; // pedido do celular que chegou antes de o navegador estar pronto

    private bool _pageLoaded;
    private string? _link; // último link pedido
    private bool _linkWaiting; // ainda não entregue à página

    private CoreWebView2? Core => PlatformView?.CoreWebView2;

    protected override WebView2 CreatePlatformView() => new() { DefaultBackgroundColor = Microsoft.UI.Colors.Black };

    private DialServer Dial => MauiContext!.Services.GetRequiredService<DialServer>();

    private async void Start()
    {
        if (_started) return;
        _started = true;
        try { await StartAsync(PlatformView); }
        catch (Exception ex)
        {
            if (VirtualView?.Window?.Page is { } page)
                await page.DisplayAlertAsync("Telona", Lang.T("Não foi possível iniciar o WebView2 (Microsoft Edge WebView2 Runtime).",
                    "WebView2 (Microsoft Edge WebView2 Runtime) could not start.") + "\n\n" + ex.Message, Lang.T("Fechar", "Close"));
            VirtualView?.ExitCommand?.Execute(null);
        }
    }

    protected override void DisconnectHandler(WebView2 platformView)
    {
        _messages = null;
        _audio.Dispose();
        platformView.Close();
        base.DisconnectHandler(platformView);
    }

    private async Task StartAsync(WebView2 web)
    {
        var dial = Dial;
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

        void UpdateAudio() => _audio.SetProcesses(env.GetProcessInfos().Select(p => p.ProcessId));
        env.ProcessInfosChanged += (_, _) => UpdateAudio();
        UpdateAudio();
        core.IsDocumentPlayingAudioChanged += (_, _) => _audio.ApplyNow();

        core.WindowCloseRequested += (_, _) => VirtualView?.ExitCommand?.Execute(null); // opção "Sair" do próprio YouTube
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.NavigationStarting += OnNavigationStarting;
        core.NavigationCompleted += OnNavigationCompleted;
        core.WebMessageReceived += OnWebMessage;
        core.AddWebResourceRequestedFilter(DialServer.DialDataUrl + "*", CoreWebView2WebResourceContext.All);
        core.WebResourceRequested += OnDialData;

        await core.AddScriptToExecuteOnDocumentCreatedAsync(Resource("inject.js")
            .Replace("\"__CONFIG__\"", JsonSerializer.Serialize(new { deviceName = dial.FriendlyName, portuguese = Lang.Portuguese })));

        var window = (Microsoft.UI.Xaml.Window)VirtualView.Window.Handler!.PlatformView!;
        var media = new MediaCard(WinRT.Interop.WindowNative.GetWindowHandle(window),
            (name, value) => web.DispatcherQueue.TryEnqueue(() => SendMedia(name, value)));

        _messages = new PageMessages(core, VirtualView, dial, media);
        _messages.RetryRequested += () => GoToTv();
        _messages.LinkFailed += () => GoToTv(_link);
        GoToTv(_pendingQuery);
        FocusTv();
    }

    private void FocusTv() => PlatformView?.Focus(FocusState.Programmatic);

    private void GoToTv(string? query = null)
    {
        if (_messages is null || Core is null) { _pendingQuery = query; return; }
        var url = $"{TvUrl}?additionalDataUrl={Uri.EscapeDataString(DialServer.DialDataUrl)}";
        if (!string.IsNullOrEmpty(query)) url += "&" + query;
        Core.Navigate(url);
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
        if (!_linkWaiting || !_pageLoaded || _showingOffline || _messages is null) return;
        _linkWaiting = false;
        _messages.SendLink(_link);
    }

    private void SendMedia(string name, double? value)
    {
        if (!_showingOffline) _messages?.SendMedia(name, value);
    }

    private static bool IsYouTube(string? uri) =>
        Uri.TryCreate(uri, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps &&
        (u.Host == "youtube.com" || u.Host.EndsWith(".youtube.com", StringComparison.Ordinal));

    private void OnNavigationStarting(CoreWebView2 sender, CoreWebView2NavigationStartingEventArgs e)
    {
        // O app é exclusivo do YouTube: qualquer outro destino é bloqueado.
        if (IsYouTube(e.Uri)) _showingOffline = false;
        else if (!_showingOffline) e.Cancel = true;
        if (!e.Cancel) _pageLoaded = false;
    }

    private void OnNavigationCompleted(CoreWebView2 sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (e.IsSuccess)
        {
            _pageLoaded = true;
            VirtualView?.PageLoadedCommand?.Execute(null);
            SendLink();
        }
        if (e.IsSuccess || _showingOffline || e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled) return;
        _showingOffline = true;
        sender.NavigateToString(Resource("offline.html")
            .Replace("__LANG__", Lang.T("pt-BR", "en"))
            .Replace("__TITLE__", Lang.T("Sem conexão", "No connection"))
            .Replace("__HEADING__", Lang.T("Não foi possível abrir o YouTube", "YouTube could not be opened"))
            .Replace("__TEXT__", Lang.T("Verifique a internet e tente de novo.", "Check your internet connection and try again."))
            .Replace("__RETRY__", Lang.T("Tentar de novo (A / Enter)", "Try again (A / Enter)")));
    }

    private async void OnWebMessage(CoreWebView2 sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!_showingOffline && !IsYouTube(e.Source)) return;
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
