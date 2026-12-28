namespace Telona;

/// <summary>Controle pelo celular: atende os pedidos dele e liga o servidor quando o firewall permite.</summary>
public sealed class PhoneControl
{
    private readonly DialServer _dial;
    private readonly ITvPlayer _player;

    public PhoneControl(DialServer dial, ITvPlayer player, IAppWindow window)
    {
        _dial = dial;
        _player = player;
        // O servidor avisa fora da thread da interface.
        dial.LaunchRequested += query => MainThread.BeginInvokeOnMainThread(() =>
        {
            window.BringToFront();
            player.FocusTv();
            player.GoToTv(query);
        });
        dial.StopRequested += () => MainThread.BeginInvokeOnMainThread(() => player.GoToTv());
    }

    /// <summary>Sem a regra, o Windows interromperia a TV com um aviso do firewall; a ajuda oferece criá-la.</summary>
    public void StartIfAllowed()
    {
        if (Firewall.IsAllowed) _dial.Start();
    }

    public async Task AllowAsync()
    {
        if (_dial.IsRunning) return;
        if (await Firewall.AllowAsync()) _dial.Start();
        _player.RefreshStatus();
        _player.ShowToast(_dial.IsRunning ? Lang.T("Pronto. No celular, procure por", "Done. On your phone, look for") + $" \"{_dial.FriendlyName}\""
            : Lang.T("O celular não foi liberado no firewall", "Phone access was not allowed through the firewall"));
    }
}
