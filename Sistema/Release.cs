using System.Text.Json;

namespace Telona;

/// <summary>Uma versão publicada no GitHub.</summary>
public sealed record Release(Version Version, string Url, long Size, string Sha256)
{
    /// <summary>Lê a resposta do GitHub sobre o último release; null se não for mais novo ou não puder ser conferido.</summary>
    public static Release? Newer(string json, Version current)
    {
        using var doc = JsonDocument.Parse(json);
        var tag = doc.RootElement.GetProperty("tag_name").GetString()!.TrimStart('v', 'V');
        if (!Version.TryParse(tag, out var parsed)) return null;
        var version = Normalize(parsed);
        if (version <= current) return null;

        foreach (var asset in doc.RootElement.GetProperty("assets").EnumerateArray())
        {
            if (!asset.GetProperty("name").GetString()!.EndsWith("-instalador.exe", StringComparison.OrdinalIgnoreCase)) continue;
            // Sem o SHA-256 publicado pelo GitHub não há como conferir o arquivo.
            if (!asset.TryGetProperty("digest", out var d) || d.GetString() is not { } digest ||
                !digest.StartsWith("sha256:", StringComparison.Ordinal)) return null;
            return new Release(version, asset.GetProperty("browser_download_url").GetString()!,
                asset.GetProperty("size").GetInt64(), digest["sha256:".Length..]);
        }
        return null;
    }

    /// <summary>1.2 e 1.2.0.0 viram 1.2.0, para serem comparadas.</summary>
    public static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));
}
