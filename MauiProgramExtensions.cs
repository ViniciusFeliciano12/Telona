namespace Telona;

/// <summary>
/// O que o app registra na injeção de dependência, por camada.
/// Tudo é singleton: há uma única janela, e cada peça vive enquanto o app estiver aberto.
/// </summary>
internal static class MauiProgramExtensions
{
    /// <summary>Liga cada controle próprio à sua implementação no Windows.</summary>
    public static MauiAppBuilder AddHandlers(this MauiAppBuilder builder) =>
        builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<TvView, TvViewHandler>());

    public static MauiAppBuilder AddServices(this MauiAppBuilder builder)
    {
        Directory.CreateDirectory(AppPaths.Data);
        builder.Services
            .AddSingleton(_ => new DialServer(AppPaths.Data))
            .AddSingleton(_ => new Updater(AppPaths.Data))
            .AddSingleton<IAppWindow, AppWindow>()
            .AddSingleton<TvPlayer>()
            .AddSingleton<ITvPlayer>(services => services.GetRequiredService<TvPlayer>())
            .AddSingleton(_ => new SleepTimer(TimeProvider.System))
            .AddSingleton<PhoneControl>()
            .AddSingleton<UpdateFlow>();
        return builder;
    }

    public static MauiAppBuilder AddViewModels(this MauiAppBuilder builder)
    {
        builder.Services
            .AddSingleton<LauncherViewModel>()
            .AddSingleton<OfflineViewModel>()
            .AddSingleton<SettingsViewModel>()
            .AddSingleton<HelpViewModel>()
            .AddSingleton<MainViewModel>();
        return builder;
    }

    public static MauiAppBuilder AddViews(this MauiAppBuilder builder)
    {
        builder.Services
            .AddSingleton<MainPage>()
            .AddSingleton<MainWindow>();
        return builder;
    }
}
