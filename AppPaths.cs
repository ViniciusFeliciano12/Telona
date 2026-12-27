namespace Telona;

/// <summary>Fora de MainWindow para que repassar um link ao navegador não carregue o MAUI.</summary>
internal static class AppPaths
{
    public static readonly string Data =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Telona");
}
