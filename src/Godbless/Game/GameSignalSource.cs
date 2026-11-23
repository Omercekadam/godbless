using System.Diagnostics;
using System.Runtime.InteropServices;
using Godbless.Core.Game;
using Godbless.Shell;

namespace Godbless.Game;

// Windows'un "tam ekran uygulama" durumu + ondeki pencerenin bulundugu ekrani kaplayip kaplamadigi.
internal static class GameSignalSource
{
    [DllImport("shell32.dll")] private static extern int SHQueryUserNotificationState(out int state);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out NativeMethods.RECT rect);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint flags);

    public static GameSignal Read()
    {
        var quns = SHQueryUserNotificationState(out var state) == 0 ? (QunsState)state : QunsState.AcceptsNotifications;
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return new GameSignal(quns, null, false, false, DateTimeOffset.Now);

        GetWindowThreadProcessId(hwnd, out var pid);
        string? process = null;
        try
        {
            using var p = Process.GetProcessById((int)pid);
            process = p.ProcessName;
        }
        catch (ArgumentException)
        {
            // surec bu arada kapandi
        }

        GetWindowRect(hwnd, out var window);
        var info = new NativeMethods.MONITORINFOEX { cbSize = Marshal.SizeOf<NativeMethods.MONITORINFOEX>() };
        NativeMethods.GetMonitorInfo(MonitorFromWindow(hwnd, 2 /* MONITOR_DEFAULTTONEAREST */), ref info);
        var m = info.rcMonitor;
        var covers = window.Left <= m.Left && window.Top <= m.Top && window.Right >= m.Right && window.Bottom >= m.Bottom;
        var primary = (info.dwFlags & 1) != 0;
        return new GameSignal(quns, process, covers, primary, DateTimeOffset.Now);
    }

    public static bool IsAlive(string processName)
    {
        var processes = Process.GetProcessesByName(processName);
        foreach (var p in processes) p.Dispose();
        return processes.Length > 0;
    }
}
