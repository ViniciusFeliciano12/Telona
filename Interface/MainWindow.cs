using Microsoft.UI.Windowing;

namespace Telona;

/// <summary>Janela única do app: liga a TV (WebView2), o servidor do celular e a tela cheia.</summary>
public class MainWindow : Window
{
    private bool _tvOpen;
    private bool _checkingUpdate;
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

        Directory.CreateDirectory(AppPaths.Data);
        _dial = new DialServer(AppPaths.Data);
        _updater = new Updater(AppPaths.Data);

        _tv = new TvView(_dial, Path.Combine(AppPaths.Data, "WebView2"));
        _tv.ExitRequested += () => Application.Current?.Quit();
        _tv.FullscreenRequested += () => SetFullscreen(!IsFullscreen);
        _tv.UpdateCheckRequested += async () => await CheckUpdateNowAsync();
        _tv.PhoneRequested += async () => await AllowPhoneAsync();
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
        if (!Updater.AutoCheck) { _updater.DeleteDownloads(); return false; }
        try
        {
            _launcher.SetBusy(Lang.T("Procurando atualizações…", "Checking for updates…"));
            return await _updater.CheckAsync(CancellationToken.None) is { } release && await InstallAsync(release);
        }
        catch (Exception ex)
        {
            // Sem internet, GitHub fora do ar...: abrir a versão atual.
            System.Diagnostics.Debug.WriteLine(ex);
            return false;
        }
    }

    /// <summary>Busca pedida na ajuda, com a TV aberta. Vale mesmo com a busca automática desligada.</summary>
    private async Task CheckUpdateNowAsync()
    {
        if (_checkingUpdate || !Updater.IsInstalled || _root.Contains(_launcher)) return;
        _checkingUpdate = true;
        try
        {
            _tv.ShowToast(Lang.T("Procurando atualizações…", "Checking for updates…"));
            if (await _updater.CheckAsync(CancellationToken.None) is not { } release)
            {
                _tv.ShowToast(Lang.T("Nenhuma atualização disponível. Versão atual:", "No updates available. Current version:") + $" {Updater.Current}");
                return;
            }

            _tv.MediaCommand("pause", null);
            _launcher.Opacity = 1;
            _root.Add(_launcher);
            if (await InstallAsync(release)) { Application.Current?.Quit(); return; }
            _root.Remove(_launcher);
            _tv.FocusTv();
            _tv.ShowToast(Lang.T("Atualização não instalada. O Telona continua na versão", "Update not installed. Telona is still on version") + $" {Updater.Current}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _tv.ShowToast(Lang.T("Não foi possível procurar atualizações. Verifique a internet e tente de novo",
                "Could not check for updates. Check your internet connection and try again"));
        }
        finally { _checkingUpdate = false; }
    }

    /// <summary>Baixa e instala, mostrando o andamento na tela de abertura. True: o app precisa fechar.</summary>
    private async Task<bool> InstallAsync(Updater.Release release)
    {
        using var skip = new CancellationTokenSource();
        void OnSkip() => skip.Cancel();
        _launcher.SkipRequested += OnSkip;
        try
        {
            var status = Lang.T("Baixando a versão", "Downloading version") + $" {release.Version}";
            _launcher.SetProgress(status, 0, release.Size);
            _launcher.ShowSkip(true);
            var progress = new Progress<long>(done => { if (!skip.IsCancellationRequested) _launcher.SetProgress(status, done, release.Size); });
            var installer = await _updater.DownloadAsync(release, progress, skip.Token);

            _launcher.ShowSkip(false);
            await Task.Yield();
            status = Lang.T("Instalando a versão", "Installing version") + $" {release.Version}";
            var reopens = Lang.T("O Telona reabre sozinho.", "Telona reopens by itself.");
            _launcher.SetBusy(status, Updater.IsPerUserInstall ? reopens
                : Lang.T("Se o Windows pedir permissão, escolha Sim.", "If Windows asks for permission, choose Yes.") + " " + reopens);
            WinUI.App.SetBlocksInstaller(false);
            if (await _updater.InstallAsync(installer, release,
                    percent => _launcher.SetProgress(status, percent / 100.0, $"{percent}%  ·  {reopens}"))) return true;
            WinUI.App.SetBlocksInstaller(true);
        }
        catch (Exception ex)
        {
            // Download interrompido, "Agora não"...: seguir na versão atual.
            System.Diagnostics.Debug.WriteLine(ex);
            WinUI.App.SetBlocksInstaller(true);
        }
        finally
        {
            _launcher.SkipRequested -= OnSkip;
            _launcher.ShowSkip(false);
        }
        return false;
    }

    private async Task AllowPhoneAsync()
    {
        if (_dial.IsRunning) return;
        if (await Firewall.AllowAsync()) _dial.Start();
        _tv.RefreshStatus();
        _tv.ShowToast(_dial.IsRunning ? Lang.T("Pronto. No celular, procure por", "Done. On your phone, look for") + $" \"{_dial.FriendlyName}\""
            : Lang.T("O celular não foi liberado no firewall", "Phone access was not allowed through the firewall"));
    }

    /// <summary>Carrega a TV por trás da tela de abertura, que só sai quando há o que mostrar.</summary>
    private async Task OpenTvAsync()
    {
        _launcher.ShowSkip(false);
        _launcher.SetBusy(Lang.T("Abrindo o YouTube…", "Opening YouTube…"));
        var loaded = new TaskCompletionSource();
        _tv.PageLoaded += () => loaded.TrySetResult();
        if (Native is { } window)
        {
            var media = new MediaCard(WinRT.Interop.WindowNative.GetWindowHandle(window),
                (name, value) => Dispatcher.Dispatch(() => _tv.MediaCommand(name, value)));
            _tv.MediaChanged += media.Update;
        }
        // Sem a regra, o Windows interromperia a TV com um aviso do firewall; a ajuda oferece criá-la.
        if (Firewall.IsAllowed) _dial.Start();
        _root.Insert(0, _tv);
        _tvOpen = true;
        if (Links.TakePending() is { } link) _tv.OpenLink(link);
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
        if (_tvOpen && Links.TakePending() is { } link) _tv.OpenLink(link);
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
