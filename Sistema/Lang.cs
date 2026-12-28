using System.Globalization;

namespace Telona;

/// <summary>Textos do app, no idioma escolhido nas configurações. Seguindo o Windows: português ou, nos outros idiomas, inglês.</summary>
internal static class Lang
{
    public static bool Portuguese => AppSettings.Language switch
    {
        LanguageChoice.Portuguese => true,
        LanguageChoice.English => false,
        _ => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt",
    };

    public static string T(string pt, string en) => Portuguese ? pt : en;
}
