using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Win32;

namespace Telona;

/// <summary>Regras do Firewall do Windows para o celular encontrar o Telona. Só criá-las exige administrador.</summary>
public static class Firewall
{
    private const string Rules = @"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\FirewallRules";

    /// <summary>Há uma regra que libera a entrada para este executável.</summary>
    public static bool IsAllowed
    {
        get
        {
            using var key = Registry.LocalMachine.OpenSubKey(Rules);
            return key?.GetValueNames().Any(name => key.GetValue(name) is string rule &&
                rule.Contains("|Action=Allow|") && rule.Contains("|Active=TRUE|") && rule.Contains("|Dir=In|") &&
                Environment.ExpandEnvironmentVariables(rule).Contains($"|App={Environment.ProcessPath}|", StringComparison.OrdinalIgnoreCase)) ?? false;
        }
    }

    /// <summary>Cria as regras, com um único pedido de permissão do Windows. False se ele for recusado.</summary>
    public static async Task<bool> AllowAsync()
    {
        var exe = Environment.ProcessPath!;
        if (exe.Contains('%')) return false; // o cmd trocaria por uma variável
        var netsh = $"\"{Path.Combine(Environment.SystemDirectory, "netsh.exe")}\" advfirewall firewall";
        string Add(string protocol, int port) =>
            $"{netsh} add rule name=\"Telona (celular) {protocol}\" dir=in action=allow program=\"{exe}\" protocol={protocol} localport={port} remoteip=LocalSubnet profile=any";
        // Um bloqueio antigo do Windows para este executável venceria a liberação.
        var commands = $"{netsh} delete rule name=all program=\"{exe}\" & {Add("TCP", DialServer.Port)} && {Add("UDP", 1900)}";
        try
        {
            using var cmd = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), $"/d /s /c \"{commands}\"")
                { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden });
            if (cmd is null) return false;
            await cmd.WaitForExitAsync();
            return cmd.ExitCode == 0;
        }
        catch (Win32Exception) { return false; } // permissão recusada
    }
}
