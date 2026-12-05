using System.Runtime.InteropServices;
using System.Text;
using Godbless.Core.Shell;

namespace Godbless.Shell;

// Bir ekrani tamamen kaplayan gorunur uygulama penceresini bulur (tam ekran video, cercevesiz oyun).
// Sayilmayanlar: kendi penceremiz, simge durumundakiler, gizlenmis (cloaked) pencereler, arac pencereleri ve
// tiklama gecirgen kaplamalar (NVIDIA/Discord kaplamalari), masaustu ve gorev cubugu.
internal static class FullscreenDetector
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int DWMWA_CLOAKED = 14;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int index);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out NativeMethods.RECT rect);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder name, int max);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hWnd, int attribute, out int value, int size);

    private static readonly HashSet<string> ShellClasses = ["Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd"];

    public static IntPtr Find(Rect screen, IntPtr self)
    {
        var found = IntPtr.Zero;
        EnumWindows((hWnd, _) =>
        {
            if (hWnd == self || !IsWindowVisible(hWnd) || IsIconic(hWnd)) return true;
            if ((GetWindowLong(hWnd, GWL_EXSTYLE) & (WS_EX_TOOLWINDOW | WS_EX_TRANSPARENT)) != 0) return true;
            if (!GetWindowRect(hWnd, out var r)) return true;
            if (!ZOrderPolicy.Covers(new Rect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top), screen)) return true;
            if (DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out var cloaked, sizeof(int)) == 0 && cloaked != 0) return true;
            var name = new StringBuilder(64);
            GetClassName(hWnd, name, name.Capacity);
            if (ShellClasses.Contains(name.ToString())) return true;
            found = hWnd;
            return false;
        }, IntPtr.Zero);
        return found;
    }
}
