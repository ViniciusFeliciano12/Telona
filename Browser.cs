using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Microsoft.Win32;

namespace Telona;

/// <summary>Navegador para onde vão os links que não são do YouTube quando o Telona é o app padrão.</summary>
public static class Browser
{
    private const string ProgId = "Telona.Link"; // registrado pelo instalador
    private const string Forwarded = "TELONA_ENCAMINHADO";
    private static readonly string SavedFile = Path.Combine(MainWindow.DataDir, "navegador");

    /// <summary>O instalador registrou o Telona como opção de app padrão para links.</summary>
    public static bool CanBeDefault => RegisteredFor(Registry.LocalMachine) || RegisteredFor(Registry.CurrentUser);

    /// <summary>Guarda o navegador padrão enquanto ele ainda não é o Telona.</summary>
    public static void RememberDefault()
    {
        try
        {
            if (DefaultProgId() is not { } current || current == ProgId) return;
            Directory.CreateDirectory(MainWindow.DataDir);
            File.WriteAllText(SavedFile, current);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Abre a tela do Windows em que se escolhe o app padrão; por segurança, só o usuário pode trocá-lo.</summary>
    public static void OpenDefaultAppSettings()
    {
        var scope = RegisteredFor(Registry.LocalMachine) ? "Machine" : "User";
        Process.Start(new ProcessStartInfo($"ms-settings:defaultapps?registeredApp{scope}=Telona") { UseShellExecute = true })?.Dispose();
    }

    public static void Open(string url)
    {
        // AbsoluteUri codifica aspas e espaços: o endereço não consegue virar outro argumento.
        url = new Uri(url).AbsoluteUri;
        // Se o "navegador" guardado devolver o link para cá, não insistir nele.
        var looped = Environment.GetEnvironmentVariable(Forwarded) is not null;
        if (!looped && SavedCommand() is { } saved && Start(saved, url)) return;
        if (InstalledBrowsers().Any(command => Start(command, url))) return;
        Process.Start(new ProcessStartInfo("microsoft-edge:" + url) { UseShellExecute = true })?.Dispose();
    }

    private static string? SavedCommand()
    {
        var current = DefaultProgId();
        var progId = current is not null && current != ProgId ? current
            : File.Exists(SavedFile) ? File.ReadAllText(SavedFile).Trim() : null;
        if (string.IsNullOrEmpty(progId) || progId == ProgId) return null;
        using var key = Registry.ClassesRoot.OpenSubKey(progId + @"\shell\open\command");
        return key?.GetValue(null) as string;
    }

    private static IEnumerable<string> InstalledBrowsers()
    {
        foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            using var list = root.OpenSubKey(@"SOFTWARE\Clients\StartMenuInternet");
            foreach (var name in list?.GetSubKeyNames() ?? [])
            {
                using var key = list!.OpenSubKey(name + @"\shell\open\command");
                if (key?.GetValue(null) is string { Length: > 0 } command && !command.Contains("iexplore", StringComparison.OrdinalIgnoreCase))
                    yield return command;
            }
        }
    }

    private static bool Start(string command, string url)
    {
        command = command.Trim();
        var end = command.StartsWith('"') ? command.IndexOf('"', 1)
            : command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase) is >= 0 and var i ? i + 4 : -1;
        if (end < 0) return false;
        var exe = command[..end].Trim('"');
        var args = command[end..].TrimStart('"').Trim();
        if (!File.Exists(exe) || string.Equals(exe, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) return false;

        args = args.Contains("%1") ? args.Replace("%1", url) : $"{args} \"{url}\"".Trim();
        try
        {
            var start = new ProcessStartInfo(exe, args) { UseShellExecute = false };
            start.Environment[Forwarded] = "1";
            using var process = Process.Start(start);
            return process is not null;
        }
        catch (Win32Exception) { return false; }
    }

    private static string? DefaultProgId()
    {
        var size = 260u;
        var buffer = new StringBuilder((int)size);
        return Native.AssocQueryString(0, Native.AssocStrProgId, "https", null, buffer, ref size) == 0 ? buffer.ToString() : null;
    }

    private static bool RegisteredFor(RegistryKey root)
    {
        using var key = root.OpenSubKey(@"Software\RegisteredApplications");
        return key?.GetValue("Telona") is not null;
    }
}
