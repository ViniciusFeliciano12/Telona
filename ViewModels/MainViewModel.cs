using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Telona;

/// <summary>A ordem de abertura do app e o que fazer com cada pedido da TV.</summary>
public partial class MainViewModel(
    LauncherViewModel launcher, TvPlayer player, UpdateFlow updates, PhoneControl phone, IAppWindow window) : ObservableObject
{
    private readonly TaskCompletionSource _pageLoaded = new();

    public LauncherViewModel Launcher { get; } = launcher;
    public TvPlayer Player { get; } = player;

    /// <summary>Falso durante a busca por atualização: o YouTube só carrega depois dela.</summary>
    [ObservableProperty]
    public partial bool IsTvActive { get; private set; }

    /// <summary>Procura atualização e carrega a TV por trás da tela de abertura, que só sai quando há o que mostrar.</summary>
    public async Task StartAsync()
    {
        if (await updates.RunAtStartupAsync()) { window.Quit(); return; }

        Launcher.ShowBusy(Lang.T("Abrindo o YouTube…", "Opening YouTube…"));
        phone.StartIfAllowed();
        IsTvActive = true;
        OpenPendingLink();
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
        if (IsTvActive && Links.TakePending() is { } link) Player.OpenLink(link);
    }

    [RelayCommand]
    private void PageLoaded() => _pageLoaded.TrySetResult();

    [RelayCommand]
    private void Exit() => window.Quit();

    [RelayCommand]
    private void ToggleFullscreen() => window.ToggleFullscreen();

    [RelayCommand]
    private Task AllowPhoneAsync() => phone.AllowAsync();

    [RelayCommand]
    private async Task CheckUpdateAsync()
    {
        if (await updates.RunNowAsync()) window.Quit();
    }
}
