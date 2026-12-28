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
    private static readonly string SavedFile = Path.Combine(AppPaths.Data, "navegador");

    /// <summary>O Telona já é uma opção de app padrão para links ou pode ser registrado agora; a cópia de desenvolvimento, não.</summary>
    public static bool CanBeDefault => Updater.IsInstalled || RegisteredFor(Registry.LocalMachine) || RegisteredFor(Registry.CurrentUser);

    /// <summary>O usuário escolheu o Telona para HTTP ou HTTPS.</summary>
    public static bool IsDefault => DefaultProgId("https") == ProgId || DefaultProgId("http") == ProgId;

    /// <summary>Nome do navegador que <see cref="Open"/> usaria agora.</summary>
    public static string FallbackName
    {
        get
        {
            foreach (var command in Candidates())
            {
                if (Split(command) is not var (exe, _)) continue;
                var name = FileVersionInfo.GetVersionInfo(exe).FileDescription;
                return string.IsNullOrWhiteSpace(name) ? Path.GetFileNameWithoutExtension(exe) : name;
            }
            return "Microsoft Edge";
        }
    }

    /// <summary>Guarda o navegador padrão enquanto ele ainda não é o Telona.</summary>
    public static void RememberDefault()
    {
        try
        {
            if (DefaultProgId("https") is not { } current || current == ProgId) return;
            Directory.CreateDirectory(AppPaths.Data);
            File.WriteAllText(SavedFile, current);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Abre a tela do Windows em que se escolhe o app padrão; por segurança, só o usuário pode trocá-lo.</summary>
    public static void OpenDefaultAppSettings()
    {
        var scope = "Machine";
        if (!RegisteredFor(Registry.LocalMachine))
        {
            scope = "User";
            if (Updater.IsInstalled) Register(Registry.CurrentUser, Environment.ProcessPath!);
        }
        Process.Start(new ProcessStartInfo($"ms-settings:defaultapps?registeredApp{scope}=Telona") { UseShellExecute = true })?.Dispose();
    }

    /// <summary>
    /// Oferece o Telona ao Windows como app de links, só para este usuário, para quem não marcou a opção no instalador.
    /// São as mesmas chaves de Telona.iss, que também as remove ao desinstalar.
    /// </summary>
    internal static void Register(RegistryKey root, string exe)
    {
        void Set(string path, string? name, string value)
        {
            using var key = root.CreateSubKey(path);
            key.SetValue(name, value);
        }

        const string link = @"Software\Classes\" + ProgId, capabilities = @"Software\Telona\Capabilities";
        try
        {
            Set(link, null, Lang.T("Link do YouTube", "YouTube link"));
            Set(link, "URL Protocol", "");
            Set(link + @"\Application", "ApplicationName", "Telona");
            Set(link + @"\DefaultIcon", null, exe + ",0");
            Set(link + @"\shell\open\command", null, $"\"{exe}\" \"%1\"");
            Set(capabilities, "ApplicationName", "Telona");
            Set(capabilities, "ApplicationDescription", Lang.T("Abre os vídeos do YouTube no Telona e os outros links no navegador.",
                "Opens YouTube videos in Telona and other links in your browser."));
            Set(capabilities + @"\URLAssociations", "http", ProgId);
            Set(capabilities + @"\URLAssociations", "https", ProgId);
            Set(@"Software\RegisteredApplications", "Telona", capabilities); // por último: só então o Windows o oferece
            Native.SHChangeNotify(Native.AssociationsChanged, 0, 0, 0);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
    }

    /// <summary>
    /// Abre as Configurações na página do navegador anterior, onde "Definir padrão" desfaz a troca
    /// (no Windows 10, na lista geral de apps padrão).
    /// </summary>
    public static void OpenRestoreSettings()
    {
        var page = "ms-settings:defaultapps";
        if (SavedProgId() is { } progId && RegisteredApp(progId) is var (scope, name))
            page += $"?registeredApp{scope}={Uri.EscapeDataString(name)}";
        Process.Start(new ProcessStartInfo(page) { UseShellExecute = true })?.Dispose();
    }

    public static void Open(string url)
    {
        url = SafeArgument(url);
        // Se o "navegador" guardado devolver o link para cá, não insistir nele.
        var looped = Environment.GetEnvironmentVariable(Forwarded) is not null;
        if ((looped ? InstalledBrowsers() : Candidates()).Any(command => Start(command, url))) return;
        Process.Start(new ProcessStartInfo("microsoft-edge:" + url) { UseShellExecute = true })?.Dispose();
    }

    /// <summary>
    /// O endereço segue como veio, para não alterar links de login. Só se tiver aspas, espaços ou outros
    /// caracteres que poderiam virar outro argumento é que vai na forma codificada.
    /// </summary>
    internal static string SafeArgument(string url) =>
        url.All(c => c is > ' ' and < (char)127 and not ('"' or '\\' or '<' or '>')) ? url : new Uri(url).AbsoluteUri;

    private static IEnumerable<string> Candidates() =>
        SavedCommand() is { } saved ? InstalledBrowsers().Prepend(saved) : InstalledBrowsers();

    private static string? SavedProgId()
    {
        if (DefaultProgId("https") is { } current && current != ProgId) return current;
        try
        {
            var saved = File.Exists(SavedFile) ? File.ReadAllText(SavedFile).Trim() : "";
            return saved.Length == 0 || saved == ProgId ? null : saved;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    private static string? SavedCommand()
    {
        if (SavedProgId() is not { } progId) return null;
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

    /// <summary>Nome com que o navegador se registrou no Windows, exigido pelo endereço da página dele.</summary>
    private static (string Scope, string Name)? RegisteredApp(string progId)
    {
        foreach (var (root, scope) in new[] { (Registry.CurrentUser, "User"), (Registry.LocalMachine, "Machine") })
        {
            using var apps = root.OpenSubKey(@"Software\RegisteredApplications");
            foreach (var name in apps?.GetValueNames() ?? [])
            {
                if (apps!.GetValue(name) is not string path) continue;
                using var links = root.OpenSubKey(path + @"\URLAssociations");
                if (links?.GetValue("https") as string == progId) return (scope, name);
            }
        }
        return null;
    }

    /// <summary>Separa executável e argumentos; null se o executável não existir ou for o próprio Telona.</summary>
    private static (string Exe, string Args)? Split(string command)
    {
        command = command.Trim();
        var end = command.StartsWith('"') ? command.IndexOf('"', 1)
            : command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase) is >= 0 and var i ? i + 4 : -1;
        if (end < 0) return null;
        var exe = command[..end].Trim('"');
        var args = command[end..].TrimStart('"').Trim();
        if (!File.Exists(exe) || string.Equals(exe, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) return null;
        return (exe, args);
    }

    private static bool Start(string command, string url)
    {
        if (Split(command) is not var (exe, args)) return false;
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

    private static string? DefaultProgId(string scheme)
    {
        var size = 260u;
        var buffer = new StringBuilder((int)size);
        return Native.AssocQueryString(0, Native.AssocStrProgId, scheme, null, buffer, ref size) == 0 ? buffer.ToString() : null;
    }

    private static bool RegisteredFor(RegistryKey root)
    {
        using var key = root.OpenSubKey(@"Software\RegisteredApplications");
        return key?.GetValue("Telona") is not null;
    }
}
