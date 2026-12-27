using System.Runtime.InteropServices;

namespace Telona;

/// <summary>
/// Quem toca o som é um processo do WebView2, e o mixer de volume mostraria "Microsoft Edge WebView2".
/// Aqui as sessões de áudio desses processos recebem o nome e o ícone do Telona.
/// </summary>
internal sealed class AudioIdentity : IDisposable
{
    // O Windows cria outra sessão quando a saída de som muda (fone, HDMI...), por isso a verificação se repete.
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

    private readonly Timer _timer;
    private readonly string _icon = Environment.ProcessPath + ",0";
    private volatile HashSet<uint> _processes = [];
    private int _busy;

    public AudioIdentity() => _timer = new Timer(_ => Apply(), null, Interval, Interval);

    /// <summary>Processos do WebView2 deste app; outros programas também usam o WebView2 e não podem ser renomeados.</summary>
    public void SetProcesses(IEnumerable<int> ids) => _processes = [.. ids.Select(id => (uint)id)];

    public void ApplyNow() => _timer.Change(TimeSpan.Zero, Interval);

    public void Dispose() => _timer.Dispose();

    private void Apply()
    {
        if (Interlocked.Exchange(ref _busy, 1) == 1) return;
        try
        {
            var devices = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            devices.EnumAudioEndpoints(Render, ActiveDevices, out var outputs);
            outputs.GetCount(out var count);
            for (var i = 0u; i < count; i++)
            {
                try { outputs.Item(i, out var output); Apply(output); }
                catch (COMException) { } // saída desconectada no meio da verificação
            }
        }
        catch (COMException) { } // serviço de áudio parado: tentar de novo na próxima vez
        finally { Volatile.Write(ref _busy, 0); }
    }

    private void Apply(IMMDevice output)
    {
        var iid = typeof(IAudioSessionManager2).GUID;
        output.Activate(ref iid, ClsctxAll, 0, out var manager);
        ((IAudioSessionManager2)manager).GetSessionEnumerator(out var sessions);
        sessions.GetCount(out var count);
        for (var i = 0; i < count; i++)
        {
            sessions.GetSession(i, out var session);
            if (session.GetProcessId(out var process) < 0 || !_processes.Contains(process)) continue;
            session.GetDisplayName(out var name);
            session.GetIconPath(out var icon);
            if (name != "Telona") session.SetDisplayName("Telona", 0);
            if (icon != _icon) session.SetIconPath(_icon, 0);
        }
    }

    private const int Render = 0;
    private const uint ActiveDevices = 1;
    private const uint ClsctxAll = 23;

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator;

    // Só os métodos usados têm assinatura real; os "_" guardam a posição dos demais na interface.

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        void EnumAudioEndpoints(int flow, uint states, out IMMDeviceCollection devices);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        void GetCount(out uint count);
        void Item(uint index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        void Activate(ref Guid iid, uint context, nint parameters, [MarshalAs(UnmanagedType.IUnknown)] out object result);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionManager2
    {
        void _GetAudioSessionControl();
        void _GetSimpleAudioVolume();
        void GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionEnumerator
    {
        void GetCount(out int count);
        void GetSession(int index, out IAudioSessionControl2 session);
    }

    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionControl2
    {
        void _GetState();
        void GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        void SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, nint context);
        void GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string path);
        void SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, nint context);
        void _GetGroupingParam();
        void _SetGroupingParam();
        void _RegisterAudioSessionNotification();
        void _UnregisterAudioSessionNotification();
        void _GetSessionIdentifier();
        void _GetSessionInstanceIdentifier();
        [PreserveSig] int GetProcessId(out uint process);
    }
}
