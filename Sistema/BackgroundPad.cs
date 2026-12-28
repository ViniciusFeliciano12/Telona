using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Telona;

/// <summary>
/// Lê o controle enquanto outro programa está em uso, se a pessoa quiser. O WebView2 só o entrega à página com o Telona em foco;
/// o XInput não tem essa regra. Ele só conhece controles de Xbox e os que se passam por um (Steam, DS4Windows).
/// </summary>
internal sealed class BackgroundPad : IDisposable
{
    private readonly Action<PadState?> _changed;
    private readonly long[] _retryAt = new long[4];
    private volatile bool _disposed;

    /// <param name="changed">Recebe cada mudança, em outra thread; null quando a página volta a ler o controle sozinha.</param>
    public BackgroundPad(Action<PadState?> changed)
    {
        _changed = changed;
        new Thread(Run) { IsBackground = true, Name = "Controle em segundo plano" }.Start();
    }

    public void Dispose() => _disposed = true;

    private void Run()
    {
        PadState? last = null;
        while (!_disposed)
        {
            var active = AppSettings.ControllerInBackground && !Native.IsInUse();
            PadState? now = active ? Read() : null;
            if (now != last) _changed(last = now);
            Thread.Sleep(active ? 16 : 100);
        }
    }

    private PadState Read()
    {
        var all = default(PadState);
        for (var i = 0; i < _retryAt.Length; i++)
        {
            if (Stopwatch.GetTimestamp() < _retryAt[i]) continue;
            if (XInputGetState(i, out var s) == 0) all = all.With(PadState.FromXInput(s.Buttons, s.LeftTrigger, s.RightTrigger, s.LeftX, s.LeftY));
            else _retryAt[i] = Stopwatch.GetTimestamp() + 2 * Stopwatch.Frequency; // consultar uma entrada vazia é lento
        }
        return all;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct State
    {
        public uint Packet;
        public ushort Buttons;
        public byte LeftTrigger, RightTrigger;
        public short LeftX, LeftY, RightX, RightY;
    }

    [DllImport("xinput1_4.dll")]
    private static extern uint XInputGetState(int index, out State state);
}
