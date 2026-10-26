using System.Runtime.InteropServices;

namespace Godbless.Shell;

internal static class NativeMethods
{
    public const int WS_EX_TOOLWINDOW = 0x00000080;
    public const int WS_EX_TOPMOST = 0x00000008;
    public const int WS_EX_NOACTIVATE = 0x08000000;
    public const int WM_MOUSEACTIVATE = 0x0021;
    public const int MA_NOACTIVATE = 3;
    public const int SW_HIDE = 0;
    public const int SW_SHOWNOACTIVATE = 4;

    private static readonly IntPtr HWND_MESSAGE = new(-3);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    public static extern void SetCurrentProcessExplicitAppUserModelID(string appId);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowEx(int exStyle, string className, string windowName, int style,
        int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(IntPtr hWnd);

    // Windows, surecin ilk ShowWindow cagrisinda baslatan surecin verdigi gosterim bicimini kullanabiliyor (spec 11.2).
    // Bu ilk cagriyi gorunmez ve etkinlesemeyen bir yalniz-mesaj penceresine harciyoruz ki panel odak calmasin.
    public static void ConsumeStartupShowCommand()
    {
        var hwnd = CreateWindowEx(0, "STATIC", string.Empty, 0, 0, 0, 0, 0, HWND_MESSAGE, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        if (hwnd == IntPtr.Zero) return;
        ShowWindow(hwnd, SW_HIDE);
        DestroyWindow(hwnd);
    }
}
