using System.Runtime.InteropServices;
using Windows.Graphics;

namespace Telona;

/// <param name="Id">Identifica o aparelho e a entrada em que está ligado; continua o mesmo ao reiniciar.</param>
internal sealed record Monitor(string Id, nint Handle, RectInt32 Area, bool IsPrimary);

/// <summary>Os monitores ligados ao PC.</summary>
internal static class Monitors
{
    public static List<Monitor> All()
    {
        var found = new List<Monitor>();
        EnumDisplayMonitors(0, 0, (handle, _, _, _) =>
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfo(handle, ref info)) return true;
            var device = new DisplayDevice { Size = Marshal.SizeOf<DisplayDevice>() };
            const uint interfaceName = 1;
            var id = EnumDisplayDevices(info.Device, 0, ref device, interfaceName) && device.Id.Length > 0 ? device.Id : info.Device;
            var r = info.Area;
            found.Add(new Monitor(id, handle, new RectInt32(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top), (info.Flags & 1) != 0));
            return true;
        }, 0);
        return found;
    }

    /// <summary>O monitor em que está a maior parte da janela; 0 se ela estiver minimizada ou fora da tela.</summary>
    public static nint Of(nint window) => IsIconic(window) ? 0 : MonitorFromWindow(window, 0);

    /// <summary>O nome que o próprio aparelho informa, como "LG TV"; vazio se não informar.</summary>
    public static async Task<string> NameAsync(Monitor monitor)
    {
        try { return (await Windows.Devices.Display.DisplayMonitor.FromInterfaceIdAsync(monitor.Id))?.DisplayName ?? ""; }
        catch (Exception ex) when (ex is COMException or ArgumentException or IOException or UnauthorizedAccessException) { return ""; }
    }

    private delegate bool MonitorProc(nint monitor, nint dc, nint area, nint data);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(nint dc, nint clip, MonitorProc callback, nint data);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromWindow(nint window, uint fallback);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint window);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplayDevicesW")]
    private static extern bool EnumDisplayDevices(string device, uint index, ref DisplayDevice info, uint flags);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Area, WorkArea;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDevice
    {
        public int Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Key;
    }
}
