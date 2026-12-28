namespace Telona;

/// <summary>Leva os pedidos ao <see cref="TvView"/> ligado a ele no XAML, que os entrega ao handler.</summary>
public sealed class TvPlayer : ITvPlayer
{
    /// <summary>Nome do comando, que é uma chave de <see cref="TvViewHandler.TvCommands"/>, e argumento.</summary>
    internal event Action<string, object?>? CommandRequested;

    public void GoToTv(string? query = null) => CommandRequested?.Invoke(nameof(GoToTv), query);
    public void OpenLink(string query) => CommandRequested?.Invoke(nameof(OpenLink), query);
    public void Pause() => CommandRequested?.Invoke(nameof(Pause), null);
    public void ShowToast(string text) => CommandRequested?.Invoke(nameof(ShowToast), text);
    public void RefreshStatus() => CommandRequested?.Invoke(nameof(RefreshStatus), null);
    public void FocusTv() => CommandRequested?.Invoke(nameof(FocusTv), null);
}
