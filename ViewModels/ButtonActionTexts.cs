namespace Telona;

/// <summary>O nome de cada ação dos botões do controle, para a ajuda e as configurações.</summary>
internal static class ButtonActionTexts
{
    public static string Of(ButtonAction action) => action switch
    {
        ButtonAction.PlayPause => Texts.Help_PlayPause,
        ButtonAction.Rewind => Texts.Action_Rewind,
        ButtonAction.Forward => Texts.Action_Forward,
        ButtonAction.PreviousVideo => Texts.Action_PreviousVideo,
        ButtonAction.NextVideo => Texts.Action_NextVideo,
        ButtonAction.Share => Texts.Help_ShareVideo,
        ButtonAction.VolumeDown => Texts.Action_VolumeDown,
        ButtonAction.VolumeUp => Texts.Action_VolumeUp,
        ButtonAction.Mute => Texts.Action_Mute,
        ButtonAction.Fullscreen => Texts.Help_FullScreen,
        ButtonAction.Settings => Texts.Common_Settings,
        _ => Texts.Action_None,
    };
}
