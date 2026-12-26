namespace Telona;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp() => MauiApp.CreateBuilder()
        .UseMauiApp<App>()
        .ConfigureMauiHandlers(handlers => handlers.AddHandler<TvView, TvViewHandler>())
        .Build();
}
