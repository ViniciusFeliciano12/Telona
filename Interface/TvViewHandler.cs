using System.Text;
using System.Text.Json;
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.Web.WebView2.Core;
using QRCoder;
using WebView2 = Microsoft.UI.Xaml.Controls.WebView2;

namespace Telona;

/// <summary>Implementa o <see cref="TvView"/> com o WebView2 nativo do Windows.</summary>
public class TvViewHandler() : ViewHandler<TvView, WebView2>(ViewMapper)
{
    private const string TvUrl = "https://www.youtube.com/tv";

    // youtube.com/tv só entrega a interface de TV para navegadores que se identificam como TV.
    // Com "Cobalt" o YouTube libera 1080p60; com Tizen/webOS os testes ficaram limitados a 720p30.
    private const string TvUserAgent =
        "Mozilla/5.0 (PS4; Leanback Shell) Cobalt/26.lts.0-qa; compatible; Telona/0.1";

    private readonly AudioIdentity _audio = new();
    private bool _ready;
    private bool _showingOffline;
    private string? _pendingQuery; // pedido do celular que chegou antes de o navegador estar pronto

    private bool _pageLoaded;
    private string? _link; // último link pedido
    private bool _linkWaiting; // ainda não entregue à página

    private CoreWebView2? Core => PlatformView?.CoreWebView2;

    protected override WebView2 CreatePlatformView() => new() { DefaultBackgroundColor = Microsoft.UI.Colors.Black };

    protected override async void ConnectHandler(WebView2 platformView)
    {
        base.ConnectHandler(platformView);
        try { await StartAsync(platformView); }
        catch (Exception ex)
        {
            if (VirtualView?.Window?.Page is { } page)
                await page.DisplayAlertAsync("Telona", Lang.T("Não foi possível iniciar o WebView2 (Microsoft Edge WebView2 Runtime).",
                    "WebView2 (Microsoft Edge WebView2 Runtime) could not start.") + "\n\n" + ex.Message, Lang.T("Fechar", "Close"));
            VirtualView?.RequestExit();
        }
    }

    protected override void DisconnectHandler(WebView2 platformView)
    {
        _audio.Dispose();
        platformView.Close();
        base.DisconnectHandler(platformView);
    }

    private async Task StartAsync(WebView2 web)
    {
        var dial = VirtualView.Dial;
        var env = await CoreWebView2Environment.CreateWithOptionsAsync(null, VirtualView.ProfileDir,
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

        core.WindowCloseRequested += (_, _) => VirtualView?.RequestExit(); // opção "Sair" do próprio YouTube
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.NavigationStarting += OnNavigationStarting;
        core.NavigationCompleted += OnNavigationCompleted;
        core.WebMessageReceived += OnWebMessage;
        core.AddWebResourceRequestedFilter(DialServer.DialDataUrl + "*", CoreWebView2WebResourceContext.All);
        core.WebResourceRequested += OnDialData;

        await core.AddScriptToExecuteOnDocumentCreatedAsync(Resource("inject.js")
            .Replace("\"__CONFIG__\"", JsonSerializer.Serialize(new { deviceName = dial.FriendlyName, portuguese = Lang.Portuguese })));

        _ready = true;
        GoToTv(_pendingQuery);
        FocusTv();
    }

    public void FocusTv() => PlatformView?.Focus(FocusState.Programmatic);

    public void GoToTv(string? query = null)
    {
        if (!_ready || Core is null) { _pendingQuery = query; return; }
        var url = $"{TvUrl}?additionalDataUrl={Uri.EscapeDataString(DialServer.DialDataUrl)}";
        if (!string.IsNullOrEmpty(query)) url += "&" + query;
        Core.Navigate(url);
    }

    /// <summary>
    /// Abre um link dentro da página já carregada (inject.js). Com o vídeo no endereço, o YouTube recomeçaria
    /// e perguntaria de novo quem está assistindo.
    /// </summary>
    public void OpenLink(string query)
    {
        _link = query;
        _linkWaiting = true;
        SendLink();
    }

    private void SendLink()
    {
        if (!_linkWaiting || !_pageLoaded || _showingOffline || Core is not { } core) return;
        _linkWaiting = false;
        core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "open", query = _link }));
    }

    /// <summary>Botão do cartão de mídia do Windows; quem executa é a página (inject.js).</summary>
    public void MediaCommand(string name, double? value)
    {
        if (_ready && !_showingOffline) Core?.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "media", name, value }));
    }

    public void ShowToast(string text)
    {
        if (_ready) Core?.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "toast", text }));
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
            VirtualView?.NotifyPageLoaded();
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
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var msg = doc.RootElement;
            switch (msg.GetProperty("type").GetString())
            {
                case "key":
                    await SendKeyAsync(msg.GetProperty("key").GetString()!, msg.GetProperty("phase").GetString()!);
                    break;
                case "volumeUp": Native.TapKey(Native.VolumeUp); break;
                case "volumeDown": Native.TapKey(Native.VolumeDown); break;
                case "mute": Native.TapKey(Native.VolumeMute); break;
                case "fullscreen": VirtualView?.RequestFullscreen(); break;
                case "share": await ShareAsync(sender, Text(msg, "video"), Text(msg, "list")); break;
                case "media": VirtualView?.UpdateMedia(msg.GetProperty("state")); break;
                case "status": SendStatus(); break;
                case "allowPhone": VirtualView?.RequestPhone(); break;
                case "autoUpdate": Updater.AutoCheck = !Updater.AutoCheck; SendStatus(); break;
                case "checkUpdate": VirtualView?.RequestUpdateCheck(); break;
                case "openFailed": GoToTv(_link); break;
                case "defaultApp": Browser.OpenDefaultAppSettings(); break;
                case "restoreBrowser": Browser.OpenRestoreSettings(); break;
                case "retry": GoToTv(); break;
                case "exit": VirtualView?.RequestExit(); break;
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException
                                       or System.Runtime.InteropServices.COMException)
        {
            // Mensagem malformada ou página trocando no meio do comando: ignorar.
        }
    }

    private static string? Text(JsonElement msg, string name) =>
        msg.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>Situação do celular, dos links e das atualizações, para o painel de ajuda; a dos links pode mudar no Windows a qualquer momento.</summary>
    public void SendStatus()
    {
        if (!_ready || Core is not { } core || VirtualView is null) return;
        Browser.RememberDefault();
        core.PostWebMessageAsJson(JsonSerializer.Serialize(new
        {
            type = "status",
            phone = VirtualView.Dial.IsRunning ? "on" : Firewall.IsAllowed ? "failed" : "blocked",
            links = new { available = Browser.CanBeDefault, active = Browser.IsDefault, browser = Browser.FallbackName },
            updates = new { available = Updater.IsInstalled, auto = Updater.AutoCheck, version = Updater.Current.ToString() },
        }));
    }

    /// <summary>Copia o link e devolve à página o QR code, uma linha de 0 e 1 por fileira.</summary>
    private static async Task ShareAsync(CoreWebView2 core, string? video, string? list)
    {
        if (Links.ToShareUrl(video, list) is not { } url) return;
        var copied = true;
        try { await Clipboard.Default.SetTextAsync(url); }
        catch (System.Runtime.InteropServices.COMException) { copied = false; } // outro programa está usando a área de transferência

        using var generator = new QRCodeGenerator();
        using var qr = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
        var rows = qr.ModuleMatrix.Select(row => string.Concat(row.Cast<bool>().Select(dark => dark ? '1' : '0')));
        core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "share", url, copied, qr = rows }));
    }

    private static readonly Dictionary<string, int> Keys = new()
    {
        ["ArrowUp"] = 38, ["ArrowDown"] = 40, ["ArrowLeft"] = 37, ["ArrowRight"] = 39,
        ["Enter"] = 13, ["Escape"] = 27,
        ["MediaPlayPause"] = 179, ["MediaRewind"] = 227, ["MediaFastForward"] = 228,
        ["MediaTrackNext"] = 176, ["MediaTrackPrevious"] = 177,
    };

    /// <summary>Envia a tecla pelo protocolo do navegador, para a página tratá-la como um teclado/controle real.</summary>
    private async Task SendKeyAsync(string key, string phase)
    {
        if (!Keys.TryGetValue(key, out var code)) return;
        await Core!.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent", JsonSerializer.Serialize(new
        {
            type = phase == "up" ? "keyUp" : key == "Enter" ? "keyDown" : "rawKeyDown",
            key,
            code = key,
            text = key == "Enter" && phase != "up" ? "\r" : "",
            windowsVirtualKeyCode = code,
            autoRepeat = phase == "repeat",
        }));
    }

    // A página publica aqui o identificador da "tela", que o celular usa para reconectar.
    private void OnDialData(CoreWebView2 sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        if (e.Request.Method == "POST" && e.Request.Content is { } content)
        {
            using var reader = new StreamReader(content.AsStreamForRead(), Encoding.UTF8);
            VirtualView?.Dial.SetAdditionalData(reader.ReadToEnd());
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
