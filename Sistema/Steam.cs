using Microsoft.Win32;

namespace Telona;

/// <summary>Se o Telona foi adicionado à Steam, dá a ele capa, fundo e logotipo. A Steam os mostra depois de reiniciar.</summary>
internal static class Steam
{
    public static async Task AddArtAsync()
    {
        try
        {
            var done = AppSettings.SteamShortcuts;
            var added = await Task.Run(() =>
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
                return key?.GetValue("SteamPath") is string steam && Environment.ProcessPath is { } exe ? SteamArt.Add(steam, exe, done) : [];
            });
            if (added.Length == 0) return;
            AppSettings.SteamShortcuts = [.. done, .. added];
            Log.Info("Artes adicionadas à Steam");
        }
        catch (Exception ex) // é um extra: nada daqui pode atrapalhar a abertura
        {
            Log.Error("Artes da Steam", ex);
        }
    }
}
