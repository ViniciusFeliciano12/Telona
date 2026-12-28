using Microsoft.UI.Windowing;

namespace Telona;

/// <summary>A janela do app no Windows (WinUI).</summary>
internal sealed class AppWindow : IAppWindow
{
    private static Microsoft.UI.Xaml.Window? Window =>
        Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView as Microsoft.UI.Xaml.Window;

    private (bool Fullscreen, bool Notify) _applied;
    private string _monitor = AppSettings.Monitor;
    private nint _usedMonitor;

    public AppWindow()
    {
        AppSettings.Changed += () => { if (_monitor != AppSettings.Monitor) { _monitor = AppSettings.Monitor; GoToChosenMonitor(); } };
        // Depois de a tela se redesenhar com a escolha: com esta thread ocupada, a barra de tarefas chegaria a aparecer.
        AppSettings.Changed += async () => { await Task.Delay(100); ApplyNotifications(); };
        // Direto do Windows: o WinUI nem sempre avisa quando a janela ganha a frente depois de aberta.
        Native.OnForegroundChanged(ApplyNotifications);
    }

    public void GoToChosenMonitor()
    {
        if (Window is not { } window) return;
        window.AppWindow.Changed -= RememberMonitor;
        var wanted = AppSettings.Monitor == AppSettings.LastMonitor ? AppSettings.UsedMonitor : AppSettings.Monitor;
        var handle = WinRT.Interop.WindowNative.GetWindowHandle(window);
        if (Monitors.All().Find(m => m.Id == wanted) is { } monitor && monitor.Handle != Monitors.Of(handle)) MoveTo(window.AppWindow, monitor.Area);
        RememberMonitor(window.AppWindow, null);
        window.AppWindow.Changed += RememberMonitor;
    }

    // Em tela cheia a janela não aceita mudar de lugar: sai, muda e volta.
    private void MoveTo(Microsoft.UI.Windowing.AppWindow window, Windows.Graphics.RectInt32 area)
    {
        var fullscreen = window.Presenter.Kind == AppWindowPresenterKind.FullScreen;
        if (fullscreen) { window.SetPresenter(AppWindowPresenterKind.Overlapped); ApplyNotifications(); }
        if (window.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Maximized } p) p.Restore();
        var size = window.Size;
        window.Move(new(area.X + Math.Max(0, area.Width - size.Width) / 2, area.Y + Math.Max(0, area.Height - size.Height) / 2));
        if (fullscreen) EnterFullscreen();
    }

    // A cada mudança, e não ao fechar: vale mesmo se o app for encerrado à força.
    private void RememberMonitor(Microsoft.UI.Windowing.AppWindow window, AppWindowChangedEventArgs? e)
    {
        if (e is { DidPositionChange: false }) return;
        var now = Monitors.Of(Microsoft.UI.Win32Interop.GetWindowFromWindowId(window.Id));
        if (now == 0 || now == _usedMonitor) return;
        _usedMonitor = now;
        AppSettings.UsedMonitor = Monitors.All().Find(m => m.Handle == now)?.Id;
    }

    public void EnterFullscreen()
    {
        Window?.AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
        ApplyNotifications();
    }

    public void ToggleFullscreen()
    {
        if (Window is not { } window) return;
        var isFullscreen = window.AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen;
        window.AppWindow.SetPresenter(isFullscreen ? AppWindowPresenterKind.Overlapped : AppWindowPresenterKind.FullScreen);
        ApplyNotifications();
    }

    // O Windows liga o Não perturbe ao ver uma janela em tela cheia. Dá para pedir que ele não a trate assim, mas
    // então ele também não esconde a barra de tarefas; por isso a janela fica no topo. Só enquanto está em uso:
    // depois de um Alt+Tab, ela cobriria os outros programas.
    private async void ApplyNotifications()
    {
        if (Window is not { } window) return;
        var handle = WinRT.Interop.WindowNative.GetWindowHandle(window);
        var fullscreen = window.AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen;
        var notify = fullscreen && AppSettings.NotificationsInFullscreen && Native.GetForegroundWindow() == handle;
        // Enquanto a opção não for usada, nada muda: o Windows decide sozinho.
        if (_applied == (fullscreen, notify) || (!notify && _applied == default)) return;
        _applied = (fullscreen, notify);

        // Depois de entrar em tela cheia, porque nessa hora o WinUI apaga a propriedade.
        if (notify) Native.SetProp(handle, Native.NotFullscreenForShell, 1);
        else Native.RemoveProp(handle, Native.NotFullscreenForShell);
        Native.MarkFullscreen(handle, fullscreen && !notify);
        if (notify) Native.PutOnTop(handle); // só depois do aviso: antes, o Windows o ignora

        // O Windows sobe ou desce a barra de tarefas um instante depois do aviso acima, e ela não pode aparecer nesse meio-tempo.
        if (notify) await Task.Run(() => Native.StayAboveTaskbar(handle, TimeSpan.FromMilliseconds(300)));
        else
        {
            for (var i = 0; i < 50 && fullscreen && Native.GetForegroundWindow() == handle && Native.IsTaskbarOnTop(); i++) await Task.Delay(10);
            if (_applied == (fullscreen, notify)) Native.LeaveTop(handle);
        }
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
