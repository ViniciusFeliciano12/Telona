namespace Telona;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp() => MauiApp.CreateBuilder()
        .UseMauiApp<App>()
        .AddHandlers()
        .AddServices()
        .AddViewModels()
        .AddViews()
        .Build();
}
