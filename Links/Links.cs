using System.Net;
using System.Text.RegularExpressions;

namespace Telona;

/// <summary>Converte links do YouTube em endereços da interface de TV, e vice-versa.</summary>
public static partial class Links
{
    private const string OwnScheme = "telona:"; // registrado pelo instalador
    private static readonly TimeSpan PendingLifetime = TimeSpan.FromMinutes(15);

    // Em arquivo, o link chega à instância já aberta e sobrevive a uma atualização feita no meio do caminho.
    private static readonly string PendingFile = Path.Combine(AppPaths.Data, "link");

    public static bool IsWebUrl(string? text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);

    /// <summary>Link embutido em telona:https://..., usado pelo favorito do navegador; null se não for desse tipo.</summary>
    public static string? FromOwnScheme(string arg) =>
        arg.StartsWith(OwnScheme, StringComparison.OrdinalIgnoreCase) ? arg[OwnScheme.Length..] : null;

    /// <summary>Parâmetros para abrir o vídeo ou a playlist na TV; null se o link for de outra coisa.</summary>
    public static string? ToTvQuery(string url)
    {
        if (!IsWebUrl(url)) return null;
        var uri = new Uri(url);
        // Usuário ou porta no endereço não aparecem em links do YouTube de verdade.
        if (uri.UserInfo.Length > 0 || !uri.IsDefaultPort) return null;
        var path = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var args = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=', 2)).Where(p => p.Length == 2)
            .GroupBy(p => p[0]).ToDictionary(g => g.Key, g => WebUtility.UrlDecode(g.First()[1]));

        string? video;
        switch (uri.Host)
        {
            case "youtu.be":
                video = path.Length == 1 ? path[0] : null;
                break;
            case "youtube.com" or "www.youtube.com" or "m.youtube.com":
                switch (path)
                {
                    case ["watch"]: video = args.GetValueOrDefault("v"); break;
                    case ["shorts" or "live" or "embed" or "v", var id]: video = id; break;
                    case ["playlist"]: video = null; break;
                    default: return null;
                }
                break;
            default: return null;
        }

        var list = args.GetValueOrDefault("list");
        var parts = new List<string>();
        if (video is not null && VideoId().IsMatch(video)) parts.Add("v=" + video);
        if (list is not null && ListId().IsMatch(list)) parts.Add("list=" + list);
        if (parts.Count == 0) return null;
        if (Seconds(args.GetValueOrDefault("t") ?? args.GetValueOrDefault("start")) is > 0 and var t) parts.Add("t=" + t);
        return string.Join('&', parts);
    }

    /// <summary>Link curto para compartilhar; null se os identificadores vindos da página não forem válidos.</summary>
    public static string? ToShareUrl(string? video, string? list) =>
        video is not null && VideoId().IsMatch(video) ? "https://youtu.be/" + video
        : list is not null && ListId().IsMatch(list) ? "https://www.youtube.com/playlist?list=" + list
        : null;

    /// <summary>Aceita 90, 90s e 1h2m3s.</summary>
    private static int Seconds(string? text)
    {
        if (string.IsNullOrEmpty(text) || Time().Match(text) is not { Success: true } m) return 0;
        int Part(int group) => m.Groups[group].Success ? int.Parse(m.Groups[group].Value) : 0;
        return Part(1) * 3600 + Part(2) * 60 + Part(3);
    }

    public static void SavePending(string query)
    {
        Directory.CreateDirectory(AppPaths.Data);
        File.WriteAllText(PendingFile, query);
    }

    public static string? TakePending()
    {
        try
        {
            if (!File.Exists(PendingFile)) return null;
            var fresh = DateTime.UtcNow - File.GetLastWriteTimeUtc(PendingFile) < PendingLifetime;
            var query = File.ReadAllText(PendingFile);
            File.Delete(PendingFile);
            return fresh && query.Length > 0 ? query : null;
        }
        catch (IOException) { return null; }
    }

    [GeneratedRegex(@"^[A-Za-z0-9_-]{11}\z")]
    private static partial Regex VideoId();

    [GeneratedRegex(@"^[A-Za-z0-9_-]{2,64}\z")]
    private static partial Regex ListId();

    [GeneratedRegex(@"^(?:([0-9]{1,3})h)?(?:([0-9]{1,4})m)?(?:([0-9]{1,6})s?)?\z")]
    private static partial Regex Time();
}
