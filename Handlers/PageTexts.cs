namespace Telona;

/// <summary>Os textos que aparecem dentro da página. O inject.js os busca por estes nomes, com inicial minúscula.</summary>
internal static class PageTexts
{
    public static object Current => new
    {
        back = Texts.Common_Back,
        closeKeys = Texts.Common_CloseKeys,
        settings = Texts.Common_Settings,
        controllerConnected = Texts.Page_ControllerConnected,
        controllerDisconnected = Texts.Page_ControllerDisconnected,
        fullScreen = Texts.Page_FullScreen,
        help = Texts.Page_Help,
        linkCopied = Texts.Page_LinkCopied,
        linkNotCopied = Texts.Page_LinkNotCopied,
        quit = Texts.Page_Quit,
        selectToShare = Texts.Page_SelectToShare,
        share = Texts.Page_Share,
        shareVideo = Texts.Page_ShareVideo,
    };
}
