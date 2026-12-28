using CommunityToolkit.Mvvm.Input;

namespace Telona;

/// <summary>As escolhas e ações das configurações. As linhas, os textos e a navegação entre elas ficam na SettingsView.</summary>
public partial class SettingsViewModel(ITvPlayer player) : OverlayViewModel(player)
{
    public event Action? UpdateCheckRequested;

    /// <summary>Tecla repassada pela página, para a tela percorrer as linhas.</summary>
    public event Action<string>? KeyPressed;

    public string VersionText => Lang.Format(Texts.Settings_Version, Updater.Current);

    /// <summary>Só a cópia feita pelo instalador se atualiza e se oferece para abrir links.</summary>
    public bool IsInstalled => Updater.IsInstalled;

    public bool AutoUpdates
    {
        get => Updater.AutoCheck;
        set { Updater.AutoCheck = value; OnPropertyChanged(); }
    }

    // As de AppSettings avisam a mudança por ele, que atualiza a tela inteira.
    public bool NotificationsInFullscreen { get => AppSettings.NotificationsInFullscreen; set => AppSettings.NotificationsInFullscreen = value; }
    public ThemeChoice Theme { get => AppSettings.Theme; set => AppSettings.Theme = value; }
    public LanguageChoice Language { get => AppSettings.Language; set => AppSettings.Language = value; }

    public bool OpensLinks => Browser.IsDefault;
    public bool CanChangeLinks => Browser.CanBeDefault || Browser.IsDefault;
    public string LinksDetail => !CanChangeLinks ? Texts.Settings_OnlyInstalled
        : Lang.Format(OpensLinks ? Texts.Settings_LinksOnDetail : Texts.Settings_LinksOffDetail, Browser.FallbackName);

    public override void Open()
    {
        Browser.RememberDefault();
        base.Open();
    }

    /// <summary>Ao voltar ao app: a escolha dos links pode ter mudado nas Configurações do Windows.</summary>
    public void RefreshIfOpen()
    {
        if (!IsOpen) return;
        Browser.RememberDefault();
        Refresh();
        Player.FocusTv();
    }

    public override void PressKey(string key) => KeyPressed?.Invoke(key);

    // Fecha antes: o andamento aparece na TV, por trás desta tela.
    [RelayCommand]
    private void CheckUpdate()
    {
        Close();
        UpdateCheckRequested?.Invoke();
    }

    // A escolha é feita no Windows; por isso é uma ação, e não ligado/desligado.
    [RelayCommand]
    private void ChangeLinks()
    {
        if (Browser.IsDefault) Browser.OpenRestoreSettings();
        else Browser.OpenDefaultAppSettings();
    }
}
