using System.Text.Json;

namespace Telona;

/// <summary>Controle MAUI que mostra a interface de TV do YouTube.</summary>
public class TvView(DialServer dial, string profileDir) : View
{
    public DialServer Dial { get; } = dial;
    public string ProfileDir { get; } = profileDir;

    public event Action? ExitRequested;
    public event Action? FullscreenRequested;
    public event Action? PageLoaded;
    public event Action? UpdateCheckRequested;
    public event Action? PhoneRequested;
    public event Action<JsonElement>? MediaChanged;

    public void GoToTv(string? query = null) => (Handler as TvViewHandler)?.GoToTv(query);
    public void OpenLink(string query) => (Handler as TvViewHandler)?.OpenLink(query);
    public void RefreshStatus() => (Handler as TvViewHandler)?.SendStatus();
    public void ShowToast(string text) => (Handler as TvViewHandler)?.ShowToast(text);
    public void FocusTv() => (Handler as TvViewHandler)?.FocusTv();
    public void MediaCommand(string name, double? value) => (Handler as TvViewHandler)?.MediaCommand(name, value);

    internal void RequestExit() => ExitRequested?.Invoke();
    internal void RequestFullscreen() => FullscreenRequested?.Invoke();
    internal void RequestPhone() => PhoneRequested?.Invoke();
    internal void RequestUpdateCheck() => UpdateCheckRequested?.Invoke();
    internal void NotifyPageLoaded() => PageLoaded?.Invoke();
    internal void UpdateMedia(JsonElement state) => MediaChanged?.Invoke(state);
}
