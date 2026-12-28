using Microsoft.Extensions.Time.Testing;

namespace Telona;

public class CrashGuardTests
{
    private readonly FakeTimeProvider _clock = new();
    private readonly CrashGuard _guard;

    public CrashGuardTests() => _guard = new CrashGuard(_clock);

    [Fact]
    public void Para_na_terceira_queda_em_um_minuto()
    {
        Assert.True(_guard.CanRetry());
        Assert.True(_guard.CanRetry());
        Assert.False(_guard.CanRetry());
        _clock.Advance(TimeSpan.FromSeconds(61));
        Assert.True(_guard.CanRetry());
    }
}
