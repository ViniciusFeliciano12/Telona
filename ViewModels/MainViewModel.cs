using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Telona;

/// <summary>A ordem de abertura do app e o que fazer com cada pedido da TV.</summary>
public partial class MainViewModel(
    LauncherViewModel launcher, OfflineViewModel offline, SettingsViewModel settings, HelpViewModel help,
    TvPlayer player, UpdateFlow updates, PhoneControl phone, SleepTimer timer, IAppWindow window) : ObservableObject
{
    private readonly TaskCompletionSource _pageLoaded = new();

    public LauncherViewModel Launcher { get; } = launcher;
    public OfflineViewModel Offline { get; } = offline;
    public SettingsViewModel Settings { get; } = settings;
    public HelpViewModel Help { get; } = help;
    public TvPlayer Player { get; } = player;

    // Da frente para trás: as teclas vão para a primeira que estiver aberta.
    private readonly OverlayViewModel[] _overlays = [help, settings, offline];

    /// <summary>Falso durante a busca por atualização: o YouTube só carrega depois dela.</summary>
    [ObservableProperty]
    public partial bool IsTvActive { get; private set; }

    /// <summary>Procura atualização e carrega a TV por trás da tela de abertura, que só sai quando há o que mostrar.</summary>
    public async Task StartAsync()
    {
        Settings.UpdateCheckRequested += () => { if (CheckUpdateCommand.CanExecute(null)) CheckUpdateCommand.Execute(null); };
        foreach (var overlay in _overlays)
            overlay.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(OverlayViewModel.IsOpen)) Player.SetOverlayOpen(_overlays.Any(o => o.IsOpen)); };
        WatchTimer();
        if (await updates.RunAtStartupAsync()) { window.Quit(); return; }

        Launcher.ShowBusy(Texts.Launcher_OpeningYouTube);
        phone.StartIfAllowed();
        IsTvActive = true;
        OpenPendingLink();
        _ = Steam.AddArtAsync();
        await Task.WhenAny(_pageLoaded.Task, Task.Delay(TimeSpan.FromSeconds(10)));
        Launcher.IsOpen = false;
        Player.FocusTv();
    }

    /// <summary>O app foi aberto de novo, talvez por um link.</summary>
    public void OnOpenedAgain()
    {
        window.BringToFront();
        Player.FocusTv();
        OpenPendingLink();
    }

    // Antes de a TV estar ativa, o link continua guardado: se o app fechar para se atualizar, ele abre na volta.
    private void OpenPendingLink()
    {
        if (!IsTvActive || Links.TakePending() is not { } link) return;
        Help.Close();
        Settings.Close();
        Player.OpenLink(link);
    }

    [RelayCommand]
    private void PageLoaded()
    {
        _pageLoaded.TrySetResult();
        Offline.Close();
    }

    [RelayCommand]
    private void LoadFailed()
    {
        _pageLoaded.TrySetResult();
        Offline.Open();
    }

    [RelayCommand]
    private void PressOverlayKey(string key)
    {
        if (key == "F1" && !Help.IsOpen) { Settings.Close(); Help.Open(); }
        else if (key == "F2" && !Settings.IsOpen) { Help.Close(); Settings.Open(); }
        else _overlays.FirstOrDefault(o => o.IsOpen)?.PressKey(key);
    }

    private void WatchTimer()
    {
        timer.Changed += () => { Player.SetStopAtEnd(timer.Choice == SleepChoice.EndOfVideo); Settings.RefreshIfOpen(); };
        timer.EndingSoon += () => Player.ShowToast(AppSettings.WhenTimerEnds == SleepAction.Close ? Texts.Page_SleepSoonClose : Texts.Page_SleepSoonPause);
        timer.Ended += OnTimerEnded;
        Application.Current!.Dispatcher.StartTimer(TimeSpan.FromSeconds(1), () => { timer.Tick(); return true; });
    }

    private void OnTimerEnded()
    {
        Log.Info("Timer terminou: " + AppSettings.WhenTimerEnds);
        Player.Pause();
        if (AppSettings.WhenTimerEnds == SleepAction.Close) window.Quit();
    }

    [RelayCommand]
    private void VideoEnded() => timer.VideoEnded();

    [RelayCommand]
    private void Exit() => window.Quit();

    [RelayCommand]
    private void ToggleFullscreen() => window.ToggleFullscreen();

    [RelayCommand]
    private async Task CheckUpdateAsync()
    {
        if (await updates.RunNowAsync()) window.Quit();
    }
}
