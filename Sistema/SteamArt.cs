using System.Text;

namespace Telona;

/// <summary>
/// Capa, fundo e logotipo para quem adiciona o Telona à Steam como jogo não-Steam.
/// Só acrescenta imagens, uma vez por atalho: não troca as que já existem nem altera a lista de jogos da Steam.
/// </summary>
internal static class SteamArt
{
    // Os nomes que a Steam procura na pasta grid, depois do número do atalho.
    private static readonly (string Suffix, string Image)[] Images =
        [("p", "capa"), ("", "capa_horizontal"), ("_hero", "fundo"), ("_logo", "logotipo")];

    /// <summary>Põe as imagens nos atalhos de <paramref name="exe"/> que não estão em <paramref name="done"/> e devolve os que recebeu.</summary>
    public static uint[] Add(string steam, string exe, uint[] done)
    {
        var users = Path.Combine(steam, "userdata");
        if (!Directory.Exists(users)) return [];

        List<uint> added = [];
        foreach (var user in Directory.GetDirectories(users))
        {
            var config = Path.Combine(user, "config");
            var list = Path.Combine(config, "shortcuts.vdf");
            if (!File.Exists(list)) continue;

            foreach (var id in Shortcuts(File.ReadAllBytes(list), exe).Except(done))
            {
                var grid = Directory.CreateDirectory(Path.Combine(config, "grid")).FullName;
                foreach (var (suffix, image) in Images)
                {
                    // A pessoa já escolheu a dela; o .json guarda só a posição do logotipo.
                    if (Directory.EnumerateFiles(grid, $"{id}{suffix}.*").Any(f => !f.EndsWith(".json", StringComparison.OrdinalIgnoreCase))) continue;
                    using var source = typeof(SteamArt).Assembly.GetManifestResourceStream($"steam_{image}.png")!;
                    using var target = File.Create(Path.Combine(grid, $"{id}{suffix}.png"));
                    source.CopyTo(target);
                }
                added.Add(id);
            }
        }
        return [.. added.Distinct()];
    }

    /// <summary>
    /// Os números dos atalhos que abrem <paramref name="exe"/>. O shortcuts.vdf é uma árvore binária: cada item tem um byte de tipo,
    /// o nome terminado em zero e o valor; o tipo 8 fecha o grupo.
    /// </summary>
    public static IEnumerable<uint> Shortcuts(byte[] vdf, string exe)
    {
        var at = 0;
        uint id = 0;
        while (at < vdf.Length)
        {
            var type = vdf[at++];
            if (type == 8) { id = 0; continue; }
            var name = Text();
            if (type == 0) continue; // abre um grupo; os itens dele vêm a seguir
            if (type == 1)
            {
                var value = Text();
                if (id != 0 && name.Equals("exe", StringComparison.OrdinalIgnoreCase) && value.Trim('"').Equals(exe, StringComparison.OrdinalIgnoreCase))
                    yield return id;
            }
            else if (type == 2 && at + 4 <= vdf.Length)
            {
                if (name.Equals("appid", StringComparison.OrdinalIgnoreCase)) id = BitConverter.ToUInt32(vdf, at);
                at += 4;
            }
            else yield break; // formato desconhecido
        }

        string Text()
        {
            var end = Array.IndexOf(vdf, (byte)0, at);
            if (end < 0) end = vdf.Length;
            var text = Encoding.UTF8.GetString(vdf, at, end - at);
            at = Math.Min(end + 1, vdf.Length);
            return text;
        }
    }
}
