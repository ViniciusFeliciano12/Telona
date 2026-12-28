namespace Telona;

/// <summary>O que um botão do controle faz. Os nomes, com inicial minúscula, são as chaves de ACTIONS_BY_NAME no inject.js.</summary>
public enum ButtonAction { None, PlayPause, Rewind, Forward, PreviousVideo, NextVideo, Share, VolumeDown, VolumeUp, Mute, Fullscreen, Settings }

/// <summary>Quanto é preciso mover o analógico para navegar.</summary>
public enum StickSensitivity { Low, Normal, High }

/// <summary>
/// Os botões que podem ser trocados. Direcional, A, B e Start são fixos: com eles sempre dá para chegar às configurações e desfazer.
/// </summary>
public sealed record ControllerMap(
    ButtonAction X = ButtonAction.PlayPause, ButtonAction Y = ButtonAction.Share,
    ButtonAction LB = ButtonAction.Rewind, ButtonAction RB = ButtonAction.Forward,
    ButtonAction LT = ButtonAction.VolumeDown, ButtonAction RT = ButtonAction.VolumeUp,
    ButtonAction View = ButtonAction.Fullscreen)
{
    /// <summary>Ação de cada botão, pelo índice do "standard gamepad" do navegador.</summary>
    public Dictionary<int, string> ToPage() => new()
    {
        [2] = Name(X), [3] = Name(Y), [4] = Name(LB), [5] = Name(RB), [6] = Name(LT), [7] = Name(RT), [8] = Name(View),
    };

    private static string Name(ButtonAction action) => System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(action.ToString());
}
