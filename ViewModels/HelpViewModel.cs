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
        new(Texts.Help_Controller,
        [
            new(Texts.Help_Stick, Texts.Help_Navigate),
            new("A", Texts.Help_Select),
            new("B", Texts.Common_Back),
            new("X", Texts.Help_PlayPause),
            new("LB · RB", Texts.Help_RewindForward),
            new("LT · RT", Texts.Help_Volume),
            new("Y", Texts.Help_ShareVideo),
            new("View", Texts.Help_FullScreen),
            new("Start", Texts.Help_ThisHelp),
        ]),
        new(Texts.Help_Keyboard,
        [
            new(Texts.Help_ArrowKeys, Texts.Help_Navigate),
            new("Enter", Texts.Help_Select),
            new("Esc / Backspace", Texts.Common_Back),
            new(Texts.Help_SpaceKey, Texts.Help_PlayPause),
            new("+ · − · M", Texts.Help_VolumeMute),
            new("C", Texts.Help_ShareVideo),
            new("F / F11", Texts.Help_FullScreen),
            new("F1", Texts.Help_ThisHelp),
            new("F2", Texts.Common_Settings),
        ]),
        new(Texts.Help_Mouse,
        [
            new(Texts.Help_Click, Texts.Help_Select),
            new(Texts.Help_RightClick, Texts.Common_Back),
            new(Texts.Help_Wheel, Texts.Help_MoveVertically),
            new(Texts.Help_ShiftWheel, Texts.Help_MoveAlongRow),
        ]),
    ];

    public HelpAction[] Actions =>
    [
        new(Texts.Common_CloseKeys, CloseCommand),
        new(Texts.Help_SettingsKeys, OpenSettingsCommand),
        new(Texts.Help_FullScreenKeys, ToggleFullscreenCommand),
        new(Texts.Help_QuitKeys, ExitCommand),
    ];

    public string PhoneTitle => Texts.Help_Phone;

    public string PhoneText => phone.State switch
    {
        PhoneState.On => Lang.Format(Texts.Help_PhoneOn, phone.DeviceName),
        PhoneState.Failed => Texts.Help_PhoneFailed,
        _ => Texts.Help_PhoneBlocked,
    };

    public bool IsPhoneBlocked => phone.State == PhoneState.Blocked;
    public string AllowPhoneText => Texts.Help_AllowPhone;
    public string PhoneCodeText => Texts.Help_PhoneCode;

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
