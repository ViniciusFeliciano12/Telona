using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;

namespace Telona;

/// <summary>A conversa em JSON com a página (inject.js): tudo o que ela pede e tudo o que o app envia a ela.</summary>
internal sealed class PageMessages(CoreWebView2 core, TvView tv, MediaCard media)
{
    /// <summary>A página não conseguiu abrir o link enviado por <see cref="SendLink"/>.</summary>
    public event Action? LinkFailed;

    /// <summary>Em que ponto o vídeo aberto estava, em segundos, no último aviso da página: a cada mudança e a cada 5 s.</summary>
    public double VideoTime { get; private set; }

    public async Task ReceiveAsync(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var msg = doc.RootElement;
            switch (msg.GetProperty("type").GetString())
            {
                case "key":
                    await TvKeys.SendAsync(core, msg.GetProperty("key").GetString()!, msg.GetProperty("phase").GetString()!);
                    break;
                case "volumeUp": Native.TapKey(Native.VolumeUp); break;
                case "volumeDown": Native.TapKey(Native.VolumeDown); break;
                case "mute": Native.TapKey(Native.VolumeMute); break;
                case "fullscreen": Execute(tv.FullscreenCommand); break;
                case "share": await ShareAsync(Text(msg, "video"), Text(msg, "list")); break;
                case "media":
                    var state = msg.GetProperty("state");
                    VideoTime = state.GetProperty("time").GetDouble();
                    media.Update(state);
                    break;
                case "videoEnded": Execute(tv.VideoEndedCommand); break;
                case "openFailed": LinkFailed?.Invoke(); break;
                case "settings": Execute(tv.OpenSettingsCommand); break;
                case "help": Execute(tv.OpenHelpCommand); break;
                case "overlayKey": Execute(tv.OverlayKeyCommand, msg.GetProperty("key").GetString()); break;
                case "exit": Execute(tv.ExitCommand); break;
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or COMException)
        {
            // Mensagem malformada ou página trocando no meio do comando. Só o tipo do erro: o texto poderia citar o conteúdo.
            Log.Info("Mensagem da página ignorada: " + ex.GetType().Name);
        }
    }

    public void SendLink(string? query) => Send(new { type = "open", query });

    public void SendOverlayOpen(bool open) => Send(new { type = "overlayOpen", open });

    public void SendConfig() => Send(new { type = "config", config = PageConfig.Current });

    public void SendStopAtEnd(bool on) => Send(new { type = "stopAtEnd", on });

    /// <summary>O controle lido pelo app, com outro programa em uso; null devolve a leitura à página.</summary>
    public void SendPad(PadState? pad) => Send(new { type = "pad", pad = pad is { } p ? new { buttons = p.Indexes, axes = new[] { p.X, p.Y } } : null });

    /// <summary>Botão do cartão de mídia do Windows; quem executa é a página.</summary>
    public void SendMedia(string name, double? value) => Send(new { type = "media", name, value });

    public void SendToast(string text) => Send(new { type = "toast", text });

    private async Task ShareAsync(string? video, string? list)
    {
        if (await ShareCode.CreateAsync(video, list) is { } share)
            Send(new { type = "share", url = share.Url, copied = share.Copied, qr = share.Rows });
    }

    // Um comando ainda em andamento, como a busca por atualização, recusa o segundo pedido.
    private static void Execute(ICommand? command, object? argument = null)
    {
        if (command?.CanExecute(argument) == true) command.Execute(argument);
    }

    private void Send<T>(T message) => core.PostWebMessageAsJson(JsonSerializer.Serialize(message));

    private static string? Text(JsonElement msg, string name) =>
        msg.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
