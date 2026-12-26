using Microsoft.UI.Windowing;

namespace Telona;

/// <summary>Janela única do app: liga a TV (WebView2), o servidor do celular e a tela cheia.</summary>
public class MainWindow : Window
{
    private static readonly string DataDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Telona");

    private readonly DialServer _dial;
    private readonly TvView _tv;

    public static MainWindow? Current { get; private set; }

    public MainWindow()
    {
        Current = this;
        Title = "Telona";
        Width = 1280;
        Height = 720;

        Directory.CreateDirectory(DataDir);
        _dial = new DialServer(DataDir);
        _dial.Start();

        _tv = new TvView(_dial, Path.Combine(DataDir, "WebView2"));
        _tv.ExitRequested += () => Application.Current?.Quit();
        _tv.FullscreenRequested += () => SetFullscreen(!IsFullscreen);
        Page = new ContentPage { Content = _tv, BackgroundColor = Colors.Black, Padding = 0 };

        _dial.LaunchRequested += query => Dispatcher.Dispatch(() => { BringToFront(); _tv.GoToTv(query); });
        _dial.StopRequested += () => Dispatcher.Dispatch(() => _tv.GoToTv());
        Activated += OnFirstActivated;
        Destroying += (_, _) => _dial.Dispose();
    }

    private Microsoft.UI.Xaml.Window? Native => Handler?.PlatformView as Microsoft.UI.Xaml.Window;

    private bool IsFullscreen => Native?.AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen;

    // Só na primeira ativação: antes disso o MAUI ainda refaz a barra de título e sobraria
    // uma faixa de 32 px no topo da tela cheia.
    private void OnFirstActivated(object? sender, EventArgs e)
    {
        Activated -= OnFirstActivated;
        if (Native is not { } window) return;
        window.ExtendsContentIntoTitleBar = false;
        if (!Environment.GetCommandLineArgs().Contains("--janela")) SetFullscreen(true);
    }

    private void SetFullscreen(bool on) =>
        Native?.AppWindow.SetPresenter(on ? AppWindowPresenterKind.FullScreen : AppWindowPresenterKind.Overlapped);

    public void BringToFront()
    {
        if (Native is not { } window) return;
        if (window.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } p) p.Restore();
        window.Activate();
        Telona.Native.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
        _tv.FocusTv();
    }
}
