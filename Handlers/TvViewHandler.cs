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
        [nameof(ITvPlayer.ApplySettings)] = (handler, _, _) => handler.ApplySettings(),
        [nameof(ITvPlayer.SetOverlayOpen)] = (handler, _, open) => handler.SetOverlayOpen((bool)open!),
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
                await page.DisplayAlertAsync("Telona", Texts.Error_WebView2 + "\n\n" + ex.Message, Texts.Common_Close);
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

        await AddScriptAsync(core);

        var window = (Microsoft.UI.Xaml.Window)VirtualView.Window.Handler!.PlatformView!;
        var media = new MediaCard(WinRT.Interop.WindowNative.GetWindowHandle(window),
            (name, value) => web.DispatcherQueue.TryEnqueue(() => SendMedia(name, value)));

        _messages = new PageMessages(core, VirtualView, media);
        _messages.LinkFailed += () => GoToTv(_link);
        GoToTv(_pendingQuery);
        FocusTv();
    }

    private static bool IsLight => Microsoft.Maui.Controls.Application.Current?.RequestedTheme == AppTheme.Light;

    private async Task AddScriptAsync(CoreWebView2 core)
    {
        var old = _scriptId;
        _scriptId = await core.AddScriptToExecuteOnDocumentCreatedAsync(Resource("inject.js")
            .Replace("\"__CONFIG__\"", JsonSerializer.Serialize(new { texts = PageTexts.Current, light = IsLight })));
        if (old is not null) core.RemoveScriptToExecuteOnDocumentCreated(old);
    }

    /// <summary>Muda o tema e o idioma do que é do Telona na página aberta e nas próximas.</summary>
    private async void ApplySettings()
    {
        if (_messages is not { } messages || Core is not { } core) return;
        try
        {
            messages.SendAppearance(IsLight);
            await AddScriptAsync(core);
        }
        catch (System.Runtime.InteropServices.COMException) { } // o app está fechando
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
        if (Core is not { } core) return;
        try
        {
            if (new Uri(core.Source).Fragment is var page && page.StartsWith("#/watch?", StringComparison.Ordinal))
            {
                var time = await core.ExecuteScriptAsync("Math.floor(document.querySelector('.html5-video-player')?.getCurrentTime?.() || 0)");
                var parts = page["#/watch?".Length..].Split('&').Where(p => p.StartsWith("v=") || p.StartsWith("list="));
                _link = string.Join('&', parts.Append("t=" + time));
                _pageLoaded = false; // o link é para a página nova
                _linkWaiting = true;
            }
            GoToTv();
        }
        catch (System.Runtime.InteropServices.COMException) { } // o app está fechando
    }

    private void FocusTv() => PlatformView?.Focus(FocusState.Programmatic);

    private void GoToTv(string? query = null)
    {
        if (_messages is null || Core is null) { _pendingQuery = query; return; }
        var url = $"{TvUrl}?additionalDataUrl={Uri.EscapeDataString(DialServer.DialDataUrl)}";
        _language = Lang.YouTubeCode;
        if (_language is not null) url += "&hl=" + _language;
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
        }
        else if (!_showingBlank && e.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
        {
            _showingBlank = true;
            sender.NavigateToString("<!doctype html><title>Telona</title><body style=\"background:#000\">");
            VirtualView?.LoadFailedCommand?.Execute(null);
        }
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
