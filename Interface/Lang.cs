using System.Globalization;

namespace Telona;

/// <summary>Textos do app: português se o Windows estiver em português; nos outros idiomas, inglês.</summary>
internal static class Lang
{
    public static readonly bool Portuguese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt";

    public static string T(string pt, string en) => Portuguese ? pt : en;
}
