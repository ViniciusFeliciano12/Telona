namespace Telona;

/// <summary>As escolhas do usuário que o inject.js usa, no formato de config dele.</summary>
internal static class PageConfig
{
    /// <summary>Os ícones citados nos textos da página, como [B].</summary>
    private static readonly Dictionary<string, string> Icons = new[] { "B", "Start" }.ToDictionary(name => name, name =>
    {
        using var reader = new StreamReader(typeof(PageConfig).Assembly.GetManifestResourceStream($"btn_{name.ToLowerInvariant()}.svg")!);
        return "data:image/svg+xml," + Uri.EscapeDataString(reader.ReadToEnd());
    });

    public static object Current => new
    {
        texts = PageTexts.Current,
        light = Application.Current?.RequestedTheme == AppTheme.Light,
        buttons = AppSettings.Controller.ToPage(),
        icons = Icons,
        // Quanto do curso do analógico é ignorado.
        deadzone = AppSettings.Stick switch { StickSensitivity.Low => 0.7, StickSensitivity.High => 0.3, _ => 0.5 },
    };
}
