using System.Text.Json;
using Microsoft.Web.WebView2.Core;

namespace Telona;

/// <summary>Envia teclas pelo protocolo do navegador, para a página tratá-las como as de um teclado/controle real.</summary>
internal static class TvKeys
{
    private static readonly Dictionary<string, int> Codes = new()
    {
        ["ArrowUp"] = 38, ["ArrowDown"] = 40, ["ArrowLeft"] = 37, ["ArrowRight"] = 39,
        ["Enter"] = 13, ["Escape"] = 27,
        ["MediaPlayPause"] = 179, ["MediaRewind"] = 227, ["MediaFastForward"] = 228,
        ["MediaTrackNext"] = 176, ["MediaTrackPrevious"] = 177,
    };

    /// <param name="phase">"down", "repeat" ou "up".</param>
    public static async Task SendAsync(CoreWebView2 core, string key, string phase)
    {
        if (!Codes.TryGetValue(key, out var code)) return;
        await core.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent", JsonSerializer.Serialize(new
        {
            type = phase == "up" ? "keyUp" : key == "Enter" ? "keyDown" : "rawKeyDown",
            key,
            code = key,
            text = key == "Enter" && phase != "up" ? "\r" : "",
            windowsVirtualKeyCode = code,
            autoRepeat = phase == "repeat",
        }));
    }
}
