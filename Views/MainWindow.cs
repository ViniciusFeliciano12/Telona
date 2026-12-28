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

        Activated += OnFirstActivated;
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
            if (!Environment.GetCommandLineArgs().Contains("--janela")) _window.EnterFullscreen();
            await _model.StartAsync();
        });
    }
}
