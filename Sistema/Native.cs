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

    /// <summary>Documentada em ITaskbarList2::MarkFullscreenWindow.</summary>
    public const string NotFullscreenForShell = "NonRudeHWND";

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SetPropW")]
    public static extern bool SetProp(nint window, string name, nint value);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "RemovePropW")]
    public static extern nint RemoveProp(nint window, string name);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    public static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out int process);

    /// <summary>Se a janela em uso no Windows é deste app.</summary>
    public static bool IsInUse()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var process);
        return process == Environment.ProcessId;
    }

    private delegate void WinEventProc(nint hook, uint kind, nint window, int item, int child, uint thread, uint time);

    [DllImport("user32.dll")]
    private static extern nint SetWinEventHook(uint first, uint last, nint module, WinEventProc callback, uint process, uint thread, uint flags);

    private static WinEventProc? _foregroundChanged; // o Windows guarda só o ponteiro; sem isto, seria coletado

    /// <summary>Avisa, na thread que chamou, sempre que outra janela passa a ser a que está em uso.</summary>
    public static void OnForegroundChanged(Action action)
    {
        const uint systemForeground = 0x0003;
        _foregroundChanged = (_, _, _, _, _, _, _) => action();
        SetWinEventHook(systemForeground, systemForeground, 0, _foregroundChanged, 0, 0, 0);
    }

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(nint window, int index);

    private const uint OnlyOrder = 0x0001 | 0x0002 | 0x0010; // sem mudar tamanho, posição nem foco

    public static void PutOnTop(nint window) => SetWindowPos(window, -1, 0, 0, 0, 0, OnlyOrder);

    [DllImport("user32.dll")]
    private static extern nint GetWindow(nint window, uint relation);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "FindWindowExW")]
    private static extern nint FindWindowEx(nint parent, nint after, string className, string? title);

    /// <summary>A barra de tarefas do monitor principal e as dos outros monitores.</summary>
    private static List<nint> Taskbars()
    {
        var found = new List<nint>();
        foreach (var name in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
            for (var bar = FindWindowEx(0, 0, name, null); bar != 0; bar = FindWindowEx(0, bar, name, null)) found.Add(bar);
        return found;
    }

    private static bool IsTopmost(nint window) => (GetWindowLong(window, -20) & 0x0008) != 0;

    public static bool IsTaskbarOnTop() => Taskbars().Any(IsTopmost);

    /// <summary>
    /// Volta ao topo assim que uma barra de tarefas passar à frente, antes que ela chegue a ser desenhada.
    /// Verifica sem pausa durante <paramref name="time"/>, ou até outra janela entrar em uso: não chamar na thread da interface.
    /// </summary>
    public static void StayAboveTaskbar(nint window, TimeSpan time)
    {
        const uint previous = 3; // a janela logo acima
        var bars = Taskbars();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (watch.Elapsed < time && GetForegroundWindow() == window)
        {
            for (var above = GetWindow(window, previous); above != 0; above = GetWindow(above, previous))
                if (bars.Contains(above)) { PutOnTop(window); break; }
            Thread.Sleep(0);
        }
    }

    /// <summary>Sai do topo e fica atrás da janela em uso; só sair a deixaria na frente de todas as comuns.</summary>
    public static void LeaveTop(nint window)
    {
        SetWindowPos(window, -2, 0, 0, 0, 0, OnlyOrder);
        var current = GetForegroundWindow();
        // As que estão no topo já ficam na frente.
        if (current != 0 && current != window && !IsTopmost(current)) SetWindowPos(window, current, 0, 0, 0, 0, OnlyOrder);
    }

    /// <summary>Diz ao Windows se a janela está em tela cheia. Vale na hora, sem esperar que ela mude de tamanho.</summary>
    public static void MarkFullscreen(nint window, bool fullscreen)
    {
        try
        {
            var taskbar = (ITaskbarList2)new TaskbarList();
            taskbar.HrInit();
            taskbar.MarkFullscreenWindow(window, fullscreen);
        }
        catch (COMException) { } // sem a barra de tarefas (Explorer fechado), não há o que avisar
    }

    [ComImport, Guid("56FDF344-FD6D-11d0-958A-006097C9A090")]
    private class TaskbarList;

    [ComImport, Guid("602D4995-B13A-429b-A66E-1935E44F4317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITaskbarList2
    {
        void HrInit();
        void AddTab(nint window);
        void DeleteTab(nint window);
        void ActivateTab(nint window);
        void SetActiveAlt(nint window);
        void MarkFullscreenWindow(nint window, [MarshalAs(UnmanagedType.Bool)] bool fullscreen);
    }

    public static void TapKey(byte key)
    {
        keybd_event(key, 0, 0, 0);
        keybd_event(key, 0, 2, 0);
    }
}
