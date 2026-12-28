namespace Telona;

public class LinksTests
{
    [Theory]
    [InlineData("https://youtu.be/dQw4w9WgXcQ", "v=dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ?si=abc&t=90", "v=dQw4w9WgXcQ&t=90")]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=1h2m3s", "v=dQw4w9WgXcQ&t=3723")]
    [InlineData("https://m.youtube.com/shorts/dQw4w9WgXcQ", "v=dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/live/dQw4w9WgXcQ", "v=dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ&list=PL123", "v=dQw4w9WgXcQ&list=PL123")]
    [InlineData("https://www.youtube.com/playlist?list=PL123", "list=PL123")]
    public void Links_de_video_e_playlist_abrem_na_TV(string url, string query) => Assert.Equal(query, Links.ToTvQuery(url));

    [Theory]
    [InlineData("https://www.youtube.com/")]
    [InlineData("https://www.youtube.com/@canal")]
    [InlineData("https://www.youtube.com/watch?v=curto")]
    [InlineData("https://youtube.com.exemplo.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://alguem@www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com:8080/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://exemplo.com/")]
    [InlineData("file:///C:/video")]
    [InlineData("texto")]
    public void Outros_enderecos_nao_abrem(string url) => Assert.Null(Links.ToTvQuery(url));

    [Fact]
    public void Um_identificador_nao_leva_outros_parametros() =>
        Assert.Null(Links.ToTvQuery("https://youtu.be/dQw4w9WgXcQ%26x=1"));

    [Fact]
    public void Favorito_do_navegador()
    {
        Assert.Equal("https://youtu.be/x", Links.FromOwnScheme("telona:https://youtu.be/x"));
        Assert.Null(Links.FromOwnScheme("https://youtu.be/x"));
    }

    [Fact]
    public void Compartilhar_so_aceita_identificadores_validos()
    {
        Assert.Equal("https://youtu.be/dQw4w9WgXcQ", Links.ToShareUrl("dQw4w9WgXcQ", null));
        Assert.Equal("https://www.youtube.com/playlist?list=PL123", Links.ToShareUrl(null, "PL123"));
        Assert.Null(Links.ToShareUrl("a/../b", null));
    }
}
