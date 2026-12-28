namespace Telona;

/// <summary>Decide quando vale a pena reabrir o navegador, para uma falha que se repete não virar um ciclo sem fim.</summary>
public sealed class CrashGuard(TimeProvider clock)
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);
    private const int MaxInWindow = 2;

    private readonly Queue<DateTimeOffset> _crashes = new();

    /// <summary>Anota uma queda. False a partir da terceira em um minuto.</summary>
    public bool CanRetry()
    {
        var now = clock.GetUtcNow();
        while (_crashes.TryPeek(out var first) && now - first > Window) _crashes.Dequeue();
        _crashes.Enqueue(now);
        return _crashes.Count <= MaxInWindow;
    }
}
