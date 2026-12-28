using Microsoft.Win32;

namespace Telona;

/// <summary>Abrir com o Windows, pela lista de inicialização do usuário.</summary>
internal static class Startup
{
    private const string Name = "Telona"; // o desinstalador apaga este valor
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    // Aqui o Windows anota os que foram desativados no Gerenciador de Tarefas ou nas Configurações.
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    public static bool IsOn
    {
        get
        {
            using var run = Registry.CurrentUser.OpenSubKey(RunKey);
            using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey);
            var disabled = approved?.GetValue(Name) is byte[] { Length: > 0 } state && (state[0] & 1) != 0;
            return run?.GetValue(Name) is string && !disabled;
        }
        set
        {
            try
            {
                using var run = Registry.CurrentUser.CreateSubKey(RunKey);
                using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey, writable: true);
                approved?.DeleteValue(Name, throwOnMissingValue: false);
                if (value) run.SetValue(Name, $"\"{Environment.ProcessPath}\"");
                else run.DeleteValue(Name, throwOnMissingValue: false);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                Log.Error("Abrir com o Windows", ex);
            }
        }
    }
}
