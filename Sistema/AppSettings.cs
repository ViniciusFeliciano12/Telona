using System.Text.Json;
using System.Text.Json.Serialization;

namespace Telona;

public enum ThemeChoice { Dark, Light, System }

public enum LanguageChoice { System, Portuguese, English, Spanish }

/// <summary>Escolhas do usuário, guardadas na pasta de dados. A busca automática por atualização fica no <see cref="Updater"/>.</summary>
public static class AppSettings
{
    private sealed record Data(ThemeChoice Theme = ThemeChoice.Dark, LanguageChoice Language = LanguageChoice.System,
        bool NotificationsInFullscreen = false);

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    private static readonly string File = Path.Combine(AppPaths.Data, "configuracoes.json");
    private static Data _data = Load();

    /// <summary>Avisa na thread da interface, de onde as escolhas são feitas.</summary>
    public static event Action? Changed;

    public static ThemeChoice Theme { get => _data.Theme; set => Save(_data with { Theme = value }); }

    public static LanguageChoice Language { get => _data.Language; set => Save(_data with { Language = value }); }

    /// <summary>Desligado, vale o padrão do Windows: silenciar as notificações enquanto houver um app em tela cheia.</summary>
    public static bool NotificationsInFullscreen { get => _data.NotificationsInFullscreen; set => Save(_data with { NotificationsInFullscreen = value }); }

    private static Data Load()
    {
        try { return JsonSerializer.Deserialize<Data>(System.IO.File.ReadAllText(File), Json) ?? new Data(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return new Data(); } // ainda não existe ou foi danificado
    }

    private static void Save(Data data)
    {
        if (data == _data) return;
        _data = data;
        Lang.Apply();
        try { System.IO.File.WriteAllText(File, JsonSerializer.Serialize(data, Json)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } // vale até o app fechar
        Changed?.Invoke();
    }
}
