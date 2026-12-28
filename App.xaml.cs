namespace Telona;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services, ITvPlayer player)
    {
        InitializeComponent();
        _services = services;

        ApplyTheme();
        AppSettings.Changed += () => { ApplyTheme(); player.ApplySettings(); };
        RequestedThemeChanged += (_, _) => player.ApplySettings(); // o tema do Windows também pode mudar
    }

    protected override Window CreateWindow(IActivationState? activationState) => _services.GetRequiredService<MainWindow>();

    private void ApplyTheme() => UserAppTheme = AppSettings.Theme switch
    {
        ThemeChoice.Light => AppTheme.Light,
        ThemeChoice.Dark => AppTheme.Dark,
        _ => AppTheme.Unspecified,
    };
}
