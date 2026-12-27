using Microsoft.UI.Windowing;

namespace Telona;

/// <summary>Janela única do app: liga a TV (WebView2), o servidor do celular e a tela cheia.</summary>
public class MainWindow : Window
{
    internal static readonly string DataDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Telona");

    private bool _tvOpen;
    private readonly DialServer _dial;
    private readonly TvView _tv;
    private readonly Updater _updater;
    private readonly LauncherView _launcher = new();
    private readonly Grid _root = new() { BackgroundColor = Colors.Black };

    public static MainWindow? Current { get; private set; }

    public MainWindow()
    {
        Current = this;
        Title = "Telona";
        Width = 1280;
        Height = 720;

        Directory.CreateDirectory(DataDir);
        _dial = new DialServer(DataDir);
        _updater = new Updater(DataDir);

        _tv = new TvView(_dial, Path.Combine(DataDir, "WebView2"));
        _tv.ExitRequested += () => Application.Current?.Quit();
        _tv.FullscreenRequested += () => SetFullscreen(!IsFullscreen);
        _root.Add(_launcher);
        Page = new ContentPage { Content = _root, BackgroundColor = Colors.Black, Padding = 0 };

        _dial.LaunchRequested += query => Dispatcher.Dispatch(() => { BringToFront(); _tv.GoToTv(query); });
        _dial.StopRequested += () => Dispatcher.Dispatch(() => _tv.GoToTv());
        Activated += OnFirstActivated;
        Destroying += (_, _) => _dial.Dispose();
    }

    private Microsoft.UI.Xaml.Window? Native => Handler?.PlatformView as Microsoft.UI.Xaml.Window;

    private bool IsFullscreen => Native?.AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen;

    // Só na primeira ativação: antes disso o MAUI ainda refaz a barra de título e sobraria
    // uma faixa de 32 px no topo da tela cheia.
    private void OnFirstActivated(object? sender, EventArgs e)
    {
        Activated -= OnFirstActivated;
        // Fora do evento: trocar para tela cheia enquanto o Windows ainda está mostrando a janela
        // a deixava em branco até o app ser aberto de novo.
        Native?.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, async () =>
        {
            if (Native is not { } window) return;
            window.ExtendsContentIntoTitleBar = false;
            if (!HasArg("--janela")) SetFullscreen(true);
            if (await UpdateAsync()) Application.Current?.Quit();
            else await OpenTvAsync();
        });
    }

    private static bool HasArg(string arg) => Environment.GetCommandLineArgs().Contains(arg);

    /// <summary>True se o instalador assumiu e o app precisa fechar. Qualquer falha só deixa a atualização para depois.</summary>
    private async Task<bool> UpdateAsync()
    {
        // --atualizado: aberto pelo instalador. Não procurar de novo evita um ciclo se algo der errado.
        if (!Updater.IsInstalled || HasArg("--atualizado")) return false;

        using var skip = new CancellationTokenSource();
        void OnSkip() => skip.Cancel();
        _launcher.SkipRequested += OnSkip;
        try
        {
            _launcher.SetBusy("Procurando atualizações…");
            if (await _updater.CheckAsync(skip.Token) is not { } release) return false;

            var status = $"Baixando a versão {release.Version}";
            _launcher.SetProgress(status, 0, release.Size);
            _launcher.ShowSkip(true);
            var progress = new Progress<long>(done => { if (!skip.IsCancellationRequested) _launcher.SetProgress(status, done, release.Size); });
            var installer = await _updater.DownloadAsync(release, progress, skip.Token);

            _launcher.ShowSkip(false);
            await Task.Yield();
            _launcher.SetBusy($"Instalando a versão {release.Version}", "Se o Windows pedir permissão, escolha Sim. O Telona reabre sozinho.");
            WinUI.App.SetBlocksInstaller(false);
            if (await _updater.InstallAsync(installer, release)) return true;
            WinUI.App.SetBlocksInstaller(true);
        }
        catch (Exception ex)
        {
            // Sem internet, GitHub fora do ar, "Agora não"...: abrir a versão atual.
            System.Diagnostics.Debug.WriteLine(ex);
            WinUI.App.SetBlocksInstaller(true);
        }
        finally { _launcher.SkipRequested -= OnSkip; }
        return false;
    }

    /// <summary>Carrega a TV por trás da tela de abertura, que só sai quando há o que mostrar.</summary>
    private async Task OpenTvAsync()
    {
        _launcher.ShowSkip(false);
        _launcher.SetBusy("Abrindo o YouTube…");
        var loaded = new TaskCompletionSource();
        _tv.PageLoaded += () => loaded.TrySetResult();
        if (Native is { } window)
        {
            var media = new MediaCard(WinRT.Interop.WindowNative.GetWindowHandle(window),
                (name, value) => Dispatcher.Dispatch(() => _tv.MediaCommand(name, value)));
            _tv.MediaChanged += media.Update;
        }
        _dial.Start();
        _root.Insert(0, _tv);
        _tvOpen = true;
        if (Links.TakePending() is { } link) _tv.GoToTv(link);
        await Task.WhenAny(loaded.Task, Task.Delay(TimeSpan.FromSeconds(10)));
        await _launcher.FadeToAsync(0, 250);
        _root.Remove(_launcher);
        _tv.FocusTv();
    }

    private void SetFullscreen(bool on) =>
        Native?.AppWindow.SetPresenter(on ? AppWindowPresenterKind.FullScreen : AppWindowPresenterKind.Overlapped);

    /// <summary>O app foi aberto de novo, talvez por um link. Na tela de abertura, o link espera a TV carregar.</summary>
    public void OnOpenedAgain()
    {
        BringToFront();
        if (_tvOpen && Links.TakePending() is { } link) _tv.GoToTv(link);
    }

    public void BringToFront()
    {
        if (Native is not { } window) return;
        if (window.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } p) p.Restore();
        window.Activate();
        Telona.Native.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        _tv.FocusTv();
    }
}
