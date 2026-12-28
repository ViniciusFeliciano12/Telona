using System.Runtime.InteropServices;
using System.Text;

namespace Telona;

internal static class Native
{
    public const byte VolumeMute = 0xAD;
    public const byte VolumeDown = 0xAE;
    public const byte VolumeUp = 0xAF;

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte key, byte scan, uint flags, nuint extra);

    public const int AssocStrProgId = 20;

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, EntryPoint = "AssocQueryStringW")]
    public static extern int AssocQueryString(uint flags, int kind, string association, string? extra, StringBuilder output, ref uint size);

    public const int AssociationsChanged = 0x08000000;

    [DllImport("shell32.dll")]
    public static extern void SHChangeNotify(int change, uint flags, nint item1, nint item2);

    [DllImport("user32.dll")]
    public static extern bool AllowSetForegroundWindow(int processId);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(nint window);

    public static void TapKey(byte key)
    {
        keybd_event(key, 0, 0, 0);
        keybd_event(key, 0, 2, 0);
    }
}
