using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Telona;

/// <summary>As escolhas e ações das configurações. As linhas, os textos e a navegação entre elas ficam na SettingsView.</summary>
public partial class SettingsViewModel(ITvPlayer player, SleepTimer timer) : OverlayViewModel(player)
{
    public event Action? UpdateCheckRequested;

    /// <summary>Tecla repassada pela página, para a tela percorrer as linhas.</summary>
    public event Action<string>? KeyPressed;

    public string VersionText => Lang.Format(Texts.Settings_Version, Updater.Current);

    /// <summary>Só a cópia feita pelo instalador se atualiza, abre com o Windows e se oferece para abrir links.</summary>
    public bool IsInstalled => Updater.IsInstalled;

    public bool AutoUpdates
    {
        get => Updater.AutoCheck;
        set { Updater.AutoCheck = value; OnPropertyChanged(); }
    }

    public bool OpensWithWindows
    {
        get => Startup.IsOn;
        set { if (value != Startup.IsOn) Startup.IsOn = value; OnPropertyChanged(); }
    }

    public SleepChoice Sleep
    {
        get => timer.Choice;
        set { timer.Set(value); OnPropertyChanged(); OnPropertyChanged(nameof(SleepDetail)); }
    }

    public string SleepDetail => timer.Remaining is { } left
        ? Lang.Format(Texts.Settings_SleepLeft, Math.Max(1, (int)Math.Ceiling(left.TotalMinutes)))
        : Texts.Settings_SleepDetail;

    // As de AppSettings avisam a mudança por ele, que atualiza a tela inteira.
    public SleepAction WhenTimerEnds { get => AppSettings.WhenTimerEnds; set => AppSettings.WhenTimerEnds = value; }
    public bool NotificationsInFullscreen { get => AppSettings.NotificationsInFullscreen; set => AppSettings.NotificationsInFullscreen = value; }
    public ThemeChoice Theme { get => AppSettings.Theme; set => AppSettings.Theme = value; }
    public LanguageChoice Language { get => AppSettings.Language; set => AppSettings.Language = value; }
    public string Monitor { get => AppSettings.Monitor; set => AppSettings.Monitor = value; }

    /// <summary>Os monitores ligados, para completar a lista; lidos ao abrir a tela.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<OptionItem> MonitorOptions { get; private set; } = [];

    public ButtonAction ButtonX { get => AppSettings.Controller.X; set => AppSettings.Controller = AppSettings.Controller with { X = value }; }
    public ButtonAction ButtonY { get => AppSettings.Controller.Y; set => AppSettings.Controller = AppSettings.Controller with { Y = value }; }
    public ButtonAction ButtonLB { get => AppSettings.Controller.LB; set => AppSettings.Controller = AppSettings.Controller with { LB = value }; }
    public ButtonAction ButtonRB { get => AppSettings.Controller.RB; set => AppSettings.Controller = AppSettings.Controller with { RB = value }; }
    public ButtonAction ButtonLT { get => AppSettings.Controller.LT; set => AppSettings.Controller = AppSettings.Controller with { LT = value }; }
    public ButtonAction ButtonRT { get => AppSettings.Controller.RT; set => AppSettings.Controller = AppSettings.Controller with { RT = value }; }
    public ButtonAction ButtonView { get => AppSettings.Controller.View; set => AppSettings.Controller = AppSettings.Controller with { View = value }; }
    public StickSensitivity Stick { get => AppSettings.Stick; set => AppSettings.Stick = value; }
    public bool ControllerInBackground { get => AppSettings.ControllerInBackground; set => AppSettings.ControllerInBackground = value; }

    public bool OpensLinks => Browser.IsDefault;
    public bool CanChangeLinks => Browser.CanBeDefault || Browser.IsDefault;
    public string LinksDetail => !CanChangeLinks ? Texts.Settings_OnlyInstalled
        : Lang.Format(OpensLinks ? Texts.Settings_LinksOnDetail : Texts.Settings_LinksOffDetail, Browser.FallbackName);

    public override void Open()
    {
        Browser.RememberDefault();
        base.Open();
        _ = LoadMonitorsAsync();
    }

    private async Task LoadMonitorsAsync()
    {
        var options = new List<OptionItem>();
        foreach (var monitor in Monitors.All())
        {
            var name = await Monitors.NameAsync(monitor);
            if (name.Length == 0) name = Texts.Settings_MonitorUnnamed;
            // O número distingue dois aparelhos iguais.
            var text = $"{options.Count + 1}: {name}";
            options.Add(new OptionItem(monitor.IsPrimary ? Lang.Format(Texts.Settings_MonitorMain, text) : text, monitor.Id));
        }
        // O escolhido pode estar desligado agora; sem ele na lista, pareceria que nada foi escolhido.
        if (Monitor is not (AppSettings.WindowsMonitor or AppSettings.LastMonitor) && options.All(o => !o.Value.Equals(Monitor)))
            options.Add(new OptionItem(Texts.Settings_MonitorMissing, Monitor));
        if (!options.SequenceEqual(MonitorOptions)) MonitorOptions = options;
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

    [RelayCommand]
    private void ResetController()
    {
        AppSettings.Controller = new();
        AppSettings.Stick = StickSensitivity.Normal;
        AppSettings.ControllerInBackground = false;
    }

    [RelayCommand]
    private void OpenLogs()
    {
        try
        {
            Directory.CreateDirectory(Log.Folder);
            Process.Start(new ProcessStartInfo(Log.Folder) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { Log.Error("Abrir a pasta dos registros", ex); }
    }
}
