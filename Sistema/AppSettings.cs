using System.Text.Json;
using System.Text.Json.Serialization;

namespace Telona;

public enum ThemeChoice { Dark, Light, System }

public enum LanguageChoice { System, Portuguese, English, Spanish }

/// <summary>O que o timer faz ao terminar.</summary>
public enum SleepAction { Pause, Close }

/// <summary>Escolhas do usuário, guardadas na pasta de dados. A busca automática por atualização fica no <see cref="Updater"/>.</summary>
public static class AppSettings
{
    private sealed record Data(ThemeChoice Theme = ThemeChoice.Dark, LanguageChoice Language = LanguageChoice.System,
        bool NotificationsInFullscreen = false, string Monitor = WindowsMonitor, string? UsedMonitor = null,
        SleepAction WhenTimerEnds = SleepAction.Pause, ControllerMap? Controller = null, StickSensitivity Stick = StickSensitivity.Normal, bool ControllerInBackground = false,
        uint[]? SteamShortcuts = null);

    /// <summary>Valores de <see cref="Monitor"/> que não são o identificador de um aparelho.</summary>
    public const string WindowsMonitor = "windows", LastMonitor = "ultimo";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    private static readonly string File = Path.Combine(AppPaths.Data, "configuracoes.json");
    private static Data _data = Load();

    /// <summary>Avisa na thread da interface, de onde as escolhas são feitas.</summary>
    public static event Action? Changed;

    public static ThemeChoice Theme { get => _data.Theme; set => Save(_data with { Theme = value }); }

    public static LanguageChoice Language { get => _data.Language; set => Save(_data with { Language = value }); }

    /// <summary>Desligado, vale o padrão do Windows: silenciar as notificações enquanto houver um app em tela cheia.</summary>
    public static bool NotificationsInFullscreen { get => _data.NotificationsInFullscreen; set => Save(_data with { NotificationsInFullscreen = value }); }

    /// <summary>Onde o app abre: <see cref="WindowsMonitor"/>, <see cref="LastMonitor"/> ou o identificador de um monitor.</summary>
    public static string Monitor { get => _data.Monitor; set => Save(_data with { Monitor = value }); }

    /// <summary>O monitor em que o app esteve por último. Não é uma escolha: mudá-lo não avisa ninguém.</summary>
    public static string? UsedMonitor
    {
        get => _data.UsedMonitor;
        set { if (value != _data.UsedMonitor) Write(_data = _data with { UsedMonitor = value }); }
    }

    public static SleepAction WhenTimerEnds { get => _data.WhenTimerEnds; set => Save(_data with { WhenTimerEnds = value }); }

    public static ControllerMap Controller { get => _data.Controller ?? new(); set => Save(_data with { Controller = value }); }

    public static StickSensitivity Stick { get => _data.Stick; set => Save(_data with { Stick = value }); }

    /// <summary>O controle continua valendo com outro programa em uso, para quem deixa o Telona em outra tela.</summary>
    public static bool ControllerInBackground { get => _data.ControllerInBackground; set => Save(_data with { ControllerInBackground = value }); }

    /// <summary>Atalhos da Steam que já receberam as artes; se a pessoa as apagar, elas não voltam. Também não avisa ninguém.</summary>
    public static uint[] SteamShortcuts { get => _data.SteamShortcuts ?? []; set => Write(_data = _data with { SteamShortcuts = value }); }

    private static Data Load()
    {
        try { return JsonSerializer.Deserialize<Data>(System.IO.File.ReadAllText(File), Json) ?? new Data(); }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) { return new Data(); } // primeira vez
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Log.Error("Configurações ilegíveis; valem as padrão", ex);
            return new Data();
        }
    }

    private static void Save(Data data)
    {
        if (data == _data) return;
        _data = data;
        Lang.Apply();
        Write(data);
        Changed?.Invoke();
    }

    private static void Write(Data data)
    {
        try { System.IO.File.WriteAllText(File, JsonSerializer.Serialize(data, Json)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Log.Error("Configurações não gravadas", ex); } // valem até o app fechar
    }
}
