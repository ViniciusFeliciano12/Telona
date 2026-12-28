using Microsoft.UI.Windowing;

namespace Telona;

/// <summary>A janela do app no Windows (WinUI).</summary>
internal sealed class AppWindow : IAppWindow
{
    private static Microsoft.UI.Xaml.Window? Window =>
        Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView as Microsoft.UI.Xaml.Window;

    public void EnterFullscreen() => Window?.AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);

    public void ToggleFullscreen()
    {
        if (Window is not { } window) return;
        var isFullscreen = window.AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen;
        window.AppWindow.SetPresenter(isFullscreen ? AppWindowPresenterKind.Overlapped : AppWindowPresenterKind.FullScreen);
    }

    public void BringToFront()
    {
        if (Window is not { } window) return;
        if (window.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } p) p.Restore();
        window.Activate();
        Native.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));
    }

    public void Quit() => Application.Current?.Quit();
}
