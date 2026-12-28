namespace Telona;

public enum SleepChoice { Off, Minutes30, Minutes60, Minutes90, EndOfVideo }

/// <summary>
/// Timer para dormir. Vale só até o app fechar. Quem chama <see cref="Tick"/> é o dono do relógio;
/// o fim do vídeo é percebido pela página, que avisa por <see cref="VideoEnded"/>.
/// </summary>
public sealed class SleepTimer(TimeProvider clock)
{
    private static readonly TimeSpan WarnBefore = TimeSpan.FromMinutes(1);

    private DateTimeOffset _end;
    private bool _warned;

    public SleepChoice Choice { get; private set; }

    /// <summary>A escolha mudou, pela pessoa ou porque o timer terminou.</summary>
    public event Action? Changed;

    /// <summary>Falta um minuto.</summary>
    public event Action? EndingSoon;

    public event Action? Ended;

    /// <summary>Quanto falta; null se desligado ou à espera do fim do vídeo.</summary>
    public TimeSpan? Remaining => Length(Choice) is null ? null : _end - clock.GetUtcNow();

    public void Set(SleepChoice choice)
    {
        if (choice == Choice) return; // a tela reescreve o valor ao se atualizar; isso não pode reiniciar a contagem
        Choice = choice;
        _warned = false;
        if (Length(choice) is { } length) _end = clock.GetUtcNow() + length;
        Changed?.Invoke();
    }

    public void Tick()
    {
        if (Remaining is not { } left) return;
        if (left <= TimeSpan.Zero) End();
        else if (left <= WarnBefore && !_warned) { _warned = true; EndingSoon?.Invoke(); }
    }

    public void VideoEnded()
    {
        if (Choice == SleepChoice.EndOfVideo) End();
    }

    private void End()
    {
        Set(SleepChoice.Off);
        Ended?.Invoke();
    }

    private static TimeSpan? Length(SleepChoice choice) => choice switch
    {
        SleepChoice.Minutes30 => TimeSpan.FromMinutes(30),
        SleepChoice.Minutes60 => TimeSpan.FromMinutes(60),
        SleepChoice.Minutes90 => TimeSpan.FromMinutes(90),
        _ => null,
    };
}
