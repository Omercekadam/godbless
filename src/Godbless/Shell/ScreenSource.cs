using System.Runtime.InteropServices;
using Godbless.Core.Shell;
using static Godbless.Shell.NativeMethods;

namespace Godbless.Shell;

// Ekranlari dogrudan Windows'tan okur (onbellek yok): Id kalici aygit arayuzu yolu, Index soldan saga.
internal static class ScreenSource
{
    private const uint EDD_GET_DEVICE_INTERFACE_NAME = 1;
    private const uint MONITORINFOF_PRIMARY = 1;

    public static IReadOnlyList<ScreenInfo> GetScreens()
    {
        var raw = new List<(IntPtr Handle, MONITORINFOEX Info)>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (monitor, _, _, _) =>
        {
            var info = new MONITORINFOEX { cbSize = Marshal.SizeOf<MONITORINFOEX>() };
            if (GetMonitorInfo(monitor, ref info)) raw.Add((monitor, info));
            return true;
        }, IntPtr.Zero);

        return raw
            .OrderBy(m => m.Info.rcMonitor.Left).ThenBy(m => m.Info.rcMonitor.Top)
            .Select((m, i) => new ScreenInfo(
                StableId(m.Info.szDevice),
                i + 1,
                m.Info.szDevice.TrimStart('\\', '.'),
                ToRect(m.Info.rcMonitor),
                ToRect(m.Info.rcWork),
                (m.Info.dwFlags & MONITORINFOF_PRIMARY) != 0,
                ScaleOf(m.Handle)))
            .ToList();
    }

    public static Rect ToRect(RECT r) => new(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);

    private static string StableId(string adapterDevice)
    {
        var device = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
        return EnumDisplayDevices(adapterDevice, 0, ref device, EDD_GET_DEVICE_INTERFACE_NAME) && !string.IsNullOrEmpty(device.DeviceID)
            ? device.DeviceID
            : adapterDevice;
    }

    private static double ScaleOf(IntPtr monitor) =>
        GetDpiForMonitor(monitor, 0 /* MDT_EFFECTIVE_DPI */, out var dpiX, out _) == 0 ? dpiX / 96.0 : 1.0;
}
