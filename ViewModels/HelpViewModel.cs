using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace Telona;

public sealed record HelpItem(string Control, string Action);

public sealed record HelpSection(string Title, HelpItem[] Items);

public sealed record HelpAction(string Text, ICommand Command);

/// <summary>Tela de ajuda: os controles, o celular e os atalhos.</summary>
public partial class HelpViewModel(ITvPlayer player, SettingsViewModel settings, PhoneControl phone, IAppWindow window) : OverlayViewModel(player)
{
    public HelpSection[] Sections =>
    [
        new(Lang.T("Controle", "Controller"),
        [
            new(Lang.T("Direcional / analógico", "D-pad / left stick"), Lang.T("Navegar", "Navigate")),
            new("A", Lang.T("Selecionar (segure: opções)", "Select (hold: options)")),
            new("B", Lang.T("Voltar", "Back")),
            new("X", Lang.T("Pausar / reproduzir", "Play / pause")),
            new("LB · RB", Lang.T("Retroceder · avançar", "Rewind · fast-forward")),
            new("LT · RT", "Volume"),
            new("Y", Lang.T("Compartilhar o vídeo", "Share the video")),
            new("View", Lang.T("Tela cheia / janela", "Full screen / window")),
            new("Start", Lang.T("Esta ajuda", "This help")),
        ]),
        new(Lang.T("Teclado", "Keyboard"),
        [
            new(Lang.T("Setas", "Arrow keys"), Lang.T("Navegar", "Navigate")),
            new("Enter", Lang.T("Selecionar (segure: opções)", "Select (hold: options)")),
            new("Esc / Backspace", Lang.T("Voltar", "Back")),
            new(Lang.T("Espaço / K", "Space / K"), Lang.T("Pausar / reproduzir", "Play / pause")),
            new("+ · − · M", Lang.T("Volume · mudo", "Volume · mute")),
            new("C", Lang.T("Compartilhar o vídeo", "Share the video")),
            new("F / F11", Lang.T("Tela cheia / janela", "Full screen / window")),
            new("F1", Lang.T("Esta ajuda", "This help")),
            new("F2", Lang.T("Configurações", "Settings")),
        ]),
        new("Mouse",
        [
            new(Lang.T("Clique", "Click"), Lang.T("Selecionar (segure: opções)", "Select (hold: options)")),
            new(Lang.T("Botão direito", "Right-click"), Lang.T("Voltar", "Back")),
            new(Lang.T("Roda", "Wheel"), Lang.T("Navegar na vertical", "Move up and down")),
            new(Lang.T("Shift + roda", "Shift + wheel"), Lang.T("Percorrer a fileira", "Move along the row")),
        ]),
    ];

    public HelpAction[] Actions =>
    [
        new(Lang.T("Fechar (B / Esc)", "Close (B / Esc)"), CloseCommand),
        new(Lang.T("Configurações (A / F2)", "Settings (A / F2)"), OpenSettingsCommand),
        new(Lang.T("Tela cheia (View / F11)", "Full screen (View / F11)"), ToggleFullscreenCommand),
        new(Lang.T("Sair do Telona (X / F4)", "Quit Telona (X / F4)"), ExitCommand),
    ];

    public string PhoneTitle => Lang.T("Celular", "Phone");

    public string PhoneText => phone.State switch
    {
        PhoneState.On => Lang.T($"Na mesma rede, abra o app do YouTube, toque em Transmitir e escolha \"{phone.DeviceName}\".",
            $"On the same network, open the YouTube app, tap Cast and choose \"{phone.DeviceName}\"."),
        PhoneState.Failed => Lang.T("A descoberta automática não pôde ser iniciada neste PC. Use o código da TV abaixo.",
            "Automatic discovery could not start on this PC. Use the TV code below."),
        _ => Lang.T("Para o celular encontrar este PC, libere o Telona no firewall, só para a rede local. O Windows pede permissão de administrador.",
            "To let your phone find this PC, allow Telona through the firewall, for the local network only. Windows asks for administrator permission."),
    };

    public bool IsPhoneBlocked => phone.State == PhoneState.Blocked;
    public string AllowPhoneText => Lang.T("Liberar celular (RB / F7)", "Allow phone (RB / F7)");
    public string PhoneCodeText => Lang.T("Sem depender da rede: no YouTube, abra Configurações › Vincular com o código da TV; no celular, Transmitir › Vincular com o código da TV.",
        "On any network: in YouTube, open Settings › Link with TV code; on your phone, Cast › Link with TV code.");

    public override void PressKey(string key)
    {
        switch (key)
        {
            case "Escape" or "F1": Close(); break;
            case "Enter": OpenSettings(); break;
            case "F4": Exit(); break;
            case "F7" when IsPhoneBlocked: AllowPhoneCommand.Execute(null); break;
        }
    }

    [RelayCommand]
    private void OpenSettings()
    {
        Close();
        settings.Open();
    }

    [RelayCommand]
    private void ToggleFullscreen()
    {
        window.ToggleFullscreen();
        Player.FocusTv();
    }

    [RelayCommand]
    private void Exit() => window.Quit();

    // Fecha antes: o resultado aparece num aviso na TV, por trás desta tela.
    [RelayCommand]
    private Task AllowPhoneAsync()
    {
        Close();
        return phone.AllowAsync();
    }
}
