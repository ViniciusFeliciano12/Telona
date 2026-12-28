namespace Telona;

public class ReleaseTests
{
    private static readonly Version Current = new(0, 5, 0);

    private static string Json(string tag, string asset = "Telona-9-instalador.exe", string? digest = "sha256:abc") =>
        System.Text.Json.JsonSerializer.Serialize(new
        {
            tag_name = tag,
            assets = new object[]
            {
                new { name = "notas.txt", size = 1, browser_download_url = "https://exemplo/notas", digest = "sha256:0" },
                new { name = asset, size = 42, browser_download_url = "https://exemplo/app", digest },
            },
        });

    [Theory]
    [InlineData("v0.5.1")]
    [InlineData("v0.10.0")] // e não uma comparação de texto
    [InlineData("1.0")]
    public void Versao_mais_nova_e_oferecida(string tag)
    {
        var release = Release.Newer(Json(tag), Current);
        Assert.Equal(("https://exemplo/app", 42L, "abc"), (release!.Url, release.Size, release.Sha256));
    }

    [Theory]
    [InlineData("v0.5.0")]
    [InlineData("v0.5")]
    [InlineData("v0.5.0.0")]
    [InlineData("v0.4.9")]
    [InlineData("beta")]
    public void Versao_igual_antiga_ou_ilegivel_e_ignorada(string tag) => Assert.Null(Release.Newer(Json(tag), Current));

    [Theory]
    [InlineData(null)]
    [InlineData("md5:abc")]
    public void Sem_sha256_nao_ha_atualizacao(string? digest) => Assert.Null(Release.Newer(Json("v9.0.0", digest: digest), Current));

    [Fact]
    public void Sem_instalador_nao_ha_atualizacao() => Assert.Null(Release.Newer(Json("v9.0.0", asset: "outro.zip"), Current));
}
