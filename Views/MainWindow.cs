using Microsoft.UI.Dispatching;

namespace Telona;

/// <summary>Janela única do app. O que ela sabe fazer está em <see cref="IAppWindow"/>.</summary>
public class MainWindow : Window
{
    private readonly MainViewModel _model;
    private readonly IAppWindow _window;

    public MainWindow(MainPage page, MainViewModel model, IAppWindow window, DialServer dial) : base(page)
    {
        _model = model;
        _window = window;
        Title = "Telona";
        Width = 1280;
        Height = 720;
        // Escura como o YouTube logo abaixo dela, em qualquer tema.
        TitleBar = new TitleBar { Title = Title, BackgroundColor = Color.FromArgb("#202020"), ForegroundColor = Colors.White, HeightRequest = 32 };

        Activated += OnFirstActivated;
        Activated += (_, _) => model.Settings.RefreshIfOpen();
        Destroying += (_, _) => dial.Dispose();
    }

    // Só na primeira ativação: antes disso o MAUI ainda refaz a barra de título e sobraria
    // uma faixa de 32 px no topo da tela cheia.
    private void OnFirstActivated(object? sender, EventArgs e)
    {
        Activated -= OnFirstActivated;
        if (Handler?.PlatformView is not Microsoft.UI.Xaml.Window window) return;
        // Fora do evento: trocar para tela cheia enquanto o Windows ainda está mostrando a janela
        // a deixava em branco até o app ser aberto de novo.
        window.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, async () =>
        {
            window.ExtendsContentIntoTitleBar = false;
            LightenTitleButtons(window);
            // Depois do MAUI, que os repinta ao trocar o tema.
            if (window.Content is Microsoft.UI.Xaml.FrameworkElement root)
                root.ActualThemeChanged += (_, _) => window.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => LightenTitleButtons(window));
            _window.GoToChosenMonitor();
            if (!Environment.GetCommandLineArgs().Contains("--janela")) _window.EnterFullscreen();
            await _model.StartAsync();
        });
    }

    // No tema claro, os botões seriam pretos sobre a barra escura.
    private static void LightenTitleButtons(Microsoft.UI.Xaml.Window window)
    {
        window.AppWindow.TitleBar.ButtonForegroundColor = Microsoft.UI.Colors.White;
        window.AppWindow.TitleBar.ButtonInactiveForegroundColor = Microsoft.UI.Colors.Gray;
    }
}
