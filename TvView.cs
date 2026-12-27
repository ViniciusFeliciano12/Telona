namespace Telona;

/// <summary>Controle MAUI que mostra a interface de TV do YouTube.</summary>
public class TvView(DialServer dial, string profileDir) : View
{
    public DialServer Dial { get; } = dial;
    public string ProfileDir { get; } = profileDir;

    public event Action? ExitRequested;
    public event Action? FullscreenRequested;
    public event Action? PageLoaded;

    public void GoToTv(string? query = null) => (Handler as TvViewHandler)?.GoToTv(query);
    public void FocusTv() => (Handler as TvViewHandler)?.FocusTv();

    internal void RequestExit() => ExitRequested?.Invoke();
    internal void RequestFullscreen() => FullscreenRequested?.Invoke();
    internal void NotifyPageLoaded() => PageLoaded?.Invoke();
}
