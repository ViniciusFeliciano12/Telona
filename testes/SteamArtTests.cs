using System.Text;

namespace Telona;

public sealed class SteamArtTests : IDisposable
{
    private const string Exe = @"C:\Programas\Telona\Telona.exe";
    private readonly string _steam = Directory.CreateTempSubdirectory("telona-steam").FullName;
    private string Config => Path.Combine(_steam, "userdata", "123", "config");
    private string[] Grid => Directory.Exists(Path.Combine(Config, "grid")) ? [.. Directory.GetFiles(Path.Combine(Config, "grid")).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal)] : [];

    public void Dispose() => Directory.Delete(_steam, recursive: true);

    /// <summary>Um shortcuts.vdf como o que a Steam grava.</summary>
    private static byte[] Vdf(params (uint Id, string Exe)[] shortcuts)
    {
        using var stream = new MemoryStream();
        void Raw(string text) => stream.Write(Encoding.UTF8.GetBytes(text));
        void Number(string name, uint value) { Raw($"\u0002{name}\0"); stream.Write(BitConverter.GetBytes(value)); }
        Raw("\0shortcuts\0");
        for (var i = 0; i < shortcuts.Length; i++)
        {
            Raw($"\0{i}\0");
            Number("appid", shortcuts[i].Id);
            Raw($"\u0001AppName\0Ação\0\u0001Exe\0\"{shortcuts[i].Exe}\"\0\u0001icon\0\0");
            Number("IsHidden", 0);
            Raw("\0tags\0\u00010\0Favoritos\0\b\b");
        }
        Raw("\b\b");
        return stream.ToArray();
    }

    private void Install(byte[] vdf)
    {
        Directory.CreateDirectory(Config);
        File.WriteAllBytes(Path.Combine(Config, "shortcuts.vdf"), vdf);
    }

    [Fact]
    public void Acha_so_os_atalhos_do_Telona() =>
        Assert.Equal([3254471983u, 134744072u], SteamArt.Shortcuts(Vdf((7, @"C:\Jogo.exe"), (3254471983, Exe), (134744072, Exe.ToUpperInvariant())), Exe));

    [Fact]
    public void Arquivo_cortado_ou_estranho_nao_derruba()
    {
        var vdf = Vdf((3254471983, Exe));
        for (var size = 0; size < vdf.Length; size++) _ = SteamArt.Shortcuts(vdf[..size], Exe).ToList();
        Assert.Empty(SteamArt.Shortcuts([5, 1, 2, 3], Exe));
    }

    [Fact]
    public void Poe_as_quatro_artes_sem_mexer_na_lista_da_Steam()
    {
        var vdf = Vdf((42, Exe));
        Install(vdf);
        Assert.Equal([42u], SteamArt.Add(_steam, Exe, []));
        Assert.Equal(["42.png", "42_hero.png", "42_logo.png", "42p.png"], Grid);
        Assert.Equal(vdf, File.ReadAllBytes(Path.Combine(Config, "shortcuts.vdf")));
    }

    [Fact]
    public void Mantem_a_arte_que_a_pessoa_escolheu()
    {
        Install(Vdf((42, Exe)));
        var grid = Directory.CreateDirectory(Path.Combine(Config, "grid")).FullName;
        File.WriteAllText(Path.Combine(grid, "42p.jpg"), "dela");
        File.WriteAllText(Path.Combine(grid, "42.json"), "{}"); // posição do logotipo, não uma arte
        SteamArt.Add(_steam, Exe, []);
        Assert.Equal(["42.json", "42.png", "42_hero.png", "42_logo.png", "42p.jpg"], Grid);
        Assert.Equal("dela", File.ReadAllText(Path.Combine(grid, "42p.jpg")));
    }

    [Fact]
    public void Nao_repete_em_atalho_ja_atendido_nem_sem_o_Telona_na_Steam()
    {
        Assert.Empty(SteamArt.Add(_steam, Exe, [])); // Steam sem nenhum perfil
        Install(Vdf((42, Exe), (7, @"C:\Jogo.exe")));
        Assert.Empty(SteamArt.Add(_steam, Exe, [42]));
        Assert.Empty(Grid);
    }
}
