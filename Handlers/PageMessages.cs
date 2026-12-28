using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;

namespace Telona;

/// <summary>A conversa em JSON com a página (inject.js e offline.html): tudo o que ela pede e tudo o que o app envia a ela.</summary>
internal sealed class PageMessages(CoreWebView2 core, TvView tv, DialServer dial, MediaCard media)
{
    /// <summary>"Tentar de novo" da página sem conexão.</summary>
    public event Action? RetryRequested;

    /// <summary>A página não conseguiu abrir o link enviado por <see cref="SendLink"/>.</summary>
    public event Action? LinkFailed;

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
                case "media": media.Update(msg.GetProperty("state")); break;
                case "status": SendStatus(); break;
                case "allowPhone": Execute(tv.AllowPhoneCommand); break;
                case "autoUpdate": Updater.AutoCheck = !Updater.AutoCheck; SendStatus(); break;
                case "checkUpdate": Execute(tv.CheckUpdateCommand); break;
                case "openFailed": LinkFailed?.Invoke(); break;
                case "defaultApp": Browser.OpenDefaultAppSettings(); break;
                case "restoreBrowser": Browser.OpenRestoreSettings(); break;
                case "retry": RetryRequested?.Invoke(); break;
                case "exit": Execute(tv.ExitCommand); break;
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or COMException)
        {
            // Mensagem malformada ou página trocando no meio do comando: ignorar.
        }
    }

    public void SendLink(string? query) => Send(new { type = "open", query });

    /// <summary>Botão do cartão de mídia do Windows; quem executa é a página.</summary>
    public void SendMedia(string name, double? value) => Send(new { type = "media", name, value });

    public void SendToast(string text) => Send(new { type = "toast", text });

    /// <summary>Situação do celular, dos links e das atualizações, para o painel de ajuda; a dos links pode mudar no Windows a qualquer momento.</summary>
    public void SendStatus()
    {
        Browser.RememberDefault();
        Send(new
        {
            type = "status",
            phone = dial.IsRunning ? "on" : Firewall.IsAllowed ? "failed" : "blocked",
            links = new { available = Browser.CanBeDefault, active = Browser.IsDefault, browser = Browser.FallbackName },
            updates = new { available = Updater.IsInstalled, auto = Updater.AutoCheck, version = Updater.Current.ToString() },
        });
    }

    private async Task ShareAsync(string? video, string? list)
    {
        if (await ShareCode.CreateAsync(video, list) is { } share)
            Send(new { type = "share", url = share.Url, copied = share.Copied, qr = share.Rows });
    }

    // Um comando ainda em andamento, como a busca por atualização, recusa o segundo pedido.
    private static void Execute(ICommand? command)
    {
        if (command?.CanExecute(null) == true) command.Execute(null);
    }

    private void Send<T>(T message) => core.PostWebMessageAsJson(JsonSerializer.Serialize(message));

    private static string? Text(JsonElement msg, string name) =>
        msg.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
