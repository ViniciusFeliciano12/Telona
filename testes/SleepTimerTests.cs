using Microsoft.Extensions.Time.Testing;

namespace Telona;

public class SleepTimerTests
{
    private readonly FakeTimeProvider _clock = new();
    private readonly SleepTimer _timer;
    private int _soon, _ended;

    public SleepTimerTests()
    {
        _timer = new SleepTimer(_clock);
        _timer.EndingSoon += () => _soon++;
        _timer.Ended += () => _ended++;
    }

    private void Pass(double minutes) { _clock.Advance(TimeSpan.FromMinutes(minutes)); _timer.Tick(); }

    [Fact]
    public void Avisa_um_minuto_antes_e_termina_uma_vez()
    {
        _timer.Set(SleepChoice.Minutes30);
        Pass(28.9); Assert.Equal((0, 0), (_soon, _ended));
        Pass(0.2); Pass(0.1); Assert.Equal((1, 0), (_soon, _ended));
        Pass(1); Pass(60); Assert.Equal((1, 1), (_soon, _ended));
        Assert.Equal(SleepChoice.Off, _timer.Choice);
    }

    [Fact]
    public void Repetir_a_escolha_nao_reinicia_a_contagem()
    {
        _timer.Set(SleepChoice.Minutes30);
        Pass(20);
        _timer.Set(SleepChoice.Minutes30);
        Assert.Equal(TimeSpan.FromMinutes(10), _timer.Remaining);
    }

    [Fact]
    public void Trocar_recomeca_e_avisa_de_novo()
    {
        _timer.Set(SleepChoice.Minutes30);
        Pass(29.5);
        _timer.Set(SleepChoice.Minutes60);
        Pass(59.5);
        Assert.Equal((2, 0), (_soon, _ended));
    }

    [Fact]
    public void Desligado_nao_termina()
    {
        _timer.Set(SleepChoice.Minutes30);
        _timer.Set(SleepChoice.Off);
        Pass(500);
        _timer.VideoEnded();
        Assert.Equal((0, 0), (_soon, _ended));
        Assert.Null(_timer.Remaining);
    }

    [Fact]
    public void Fim_do_video_so_vale_quando_escolhido()
    {
        _timer.Set(SleepChoice.Minutes30);
        _timer.VideoEnded();
        Assert.Equal(0, _ended);
        _timer.Set(SleepChoice.EndOfVideo);
        Pass(500);
        Assert.Equal(0, _ended);
        _timer.VideoEnded();
        Assert.Equal(1, _ended);
    }
}
