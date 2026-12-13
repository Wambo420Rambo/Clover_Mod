using System.Diagnostics;
using System.Runtime.InteropServices;

namespace CloverMod.Menu.Platform;

/// <summary>
/// Hides the overlay from screen and window capture (OBS display/window capture, screenshots, Discord share):
/// Windows' SetWindowDisplayAffinity with WDA_EXCLUDEFROMCAPTURE (Windows 10 2004 and newer), else WDA_MONITOR
/// (the window shows black in captures). Laniakea 1.3 has no option for it and keeps its window handle internal,
/// so every top-level window of this process gets the flag. OBS "Game capture" of CloverPit never shows a
/// separate overlay window anyway.
/// </summary>
internal static class CaptureGuard
{
    private const uint WdaNone = 0x00;
    private const uint WdaMonitor = 0x01;
    private const uint WdaExcludeFromCapture = 0x11;

    private static bool? applied;
    private static int frames;

    /// <summary>The last result, for the log ("" until something was applied).</summary>
    public static string State { get; private set; } = string.Empty;

    /// <summary>Call every frame: applies a change at once and checks again about every two seconds (new windows).</summary>
    public static void Tick(bool hide)
    {
        if (applied == hide && ++frames < 120)
        {
            return;
        }

        frames = 0;
        bool changed = applied != hide;
        applied = hide;
        string state = Apply(hide);
        if (changed || state != State)
        {
            State = state;
            Trace.WriteLine("CloverMod capture guard: " + state);
        }
    }

    private static string Apply(bool hide)
    {
        uint pid = (uint)Environment.ProcessId;
        int windows = 0;
        int excluded = 0;
        int monitor = 0;
        EnumWindows(
            (hwnd, _) =>
            {
                GetWindowThreadProcessId(hwnd, out uint owner);
                if (owner != pid)
                {
                    return true;
                }

                windows++;
                if (!hide)
                {
                    SetWindowDisplayAffinity(hwnd, WdaNone);
                }
                else if (GetWindowDisplayAffinity(hwnd, out uint current) && current == WdaExcludeFromCapture)
                {
                    excluded++;
                }
                else if (SetWindowDisplayAffinity(hwnd, WdaExcludeFromCapture))
                {
                    excluded++;
                }
                else if (SetWindowDisplayAffinity(hwnd, WdaMonitor))
                {
                    monitor++;
                }

                return true;
            },
            IntPtr.Zero);

        if (!hide)
        {
            return $"visible in captures ({windows} window(s))";
        }

        return monitor > 0
            ? $"{excluded} window(s) hidden, {monitor} shown black (Windows older than 10 2004)"
            : $"{excluded} of {windows} window(s) hidden from capture";
    }

    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr parameter);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowDisplayAffinity(IntPtr hwnd, out uint affinity);
}
