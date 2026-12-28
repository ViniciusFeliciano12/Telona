namespace Telona;

public class ControllerMapTests
{
    [Fact]
    public void Padrao_dos_botoes() => Assert.Equal(new Dictionary<int, string>
    {
        [2] = "playPause", [3] = "share", [4] = "rewind", [5] = "forward", [6] = "volumeDown", [7] = "volumeUp", [8] = "fullscreen",
    }, new ControllerMap().ToPage());
}
