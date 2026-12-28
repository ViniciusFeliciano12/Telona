using System.Globalization;

namespace Telona;

/// <summary>
/// O idioma dos textos do app, que ficam em Resources\Strings: Texts.resx (inglês, usado também nos idiomas sem tradução)
/// e um arquivo por idioma. A classe <see cref="Texts"/> é gerada deles na compilação.
/// </summary>
internal static class Lang
{
    /// <summary>Passa a usar o idioma escolhido nas configurações.</summary>
    public static void Apply() => Texts.Culture = AppSettings.Language switch
    {
        LanguageChoice.Portuguese => CultureInfo.GetCultureInfo("pt"),
        LanguageChoice.English => CultureInfo.GetCultureInfo("en"),
        LanguageChoice.Spanish => CultureInfo.GetCultureInfo("es"),
        _ => null, // o do Windows
    };

    /// <summary>O idioma escolhido, no código que o YouTube usa; null para o do Windows, que ele já segue.</summary>
    public static string? YouTubeCode => AppSettings.Language switch
    {
        LanguageChoice.Portuguese => "pt",
        LanguageChoice.English => "en",
        LanguageChoice.Spanish => "es-419", // da América Latina, como os textos do app
        _ => null,
    };

    /// <summary>Preenche {0}, {1}... de um texto. Os números seguem o formato do Windows.</summary>
    public static string Format(string text, params object?[] values) => string.Format(CultureInfo.CurrentCulture, text, values);
}
