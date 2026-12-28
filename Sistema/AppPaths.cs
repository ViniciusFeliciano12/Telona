namespace Telona;

/// <summary>Separado da interface para que repassar um link ao navegador não carregue o MAUI.</summary>
internal static class AppPaths
{
    public static readonly string Data =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Telona");
}
