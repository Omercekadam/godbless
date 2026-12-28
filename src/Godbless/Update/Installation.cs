using System.Diagnostics;
using System.Runtime.InteropServices;
using Godbless.Startup;

namespace Godbless.Update;

// Kurulumdan sonraki ilk acilis ve kaldirma. Ayarlar ve notlar (%AppData%\godbless) burada hic ele alinmaz.
internal static class Installation
{
    private const uint WM_CLOSE = 0x0010;

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr state);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr state);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, char[] text, int max);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    // Zip'ten acilmis eski kopyaya duzgun kapanma istegi: kayitlarini yazip cikar (ShellForm.OnFormClosing).
    public static void AskOtherCopiesToClose()
    {
        var others = new HashSet<uint>();
        foreach (var p in Process.GetProcessesByName("godbless"))
            using (p)
                if (p.Id != Environment.ProcessId) others.Add((uint)p.Id);
        if (others.Count == 0) return;
        var text = new char[16];
        EnumWindows((window, _) =>
        {
            GetWindowThreadProcessId(window, out var pid);
            if (others.Contains(pid) && new string(text, 0, GetWindowText(window, text, text.Length)) == "godbless")
                PostMessage(window, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            return true;
        }, IntPtr.Zero);
    }

    // Kaldirma kancasi: Windows ile baslama kaydi (bu kopyayi gosteriyorsa) ve tarayici onbellegi silinir.
    public static void CleanUp()
    {
        AutoStart.RemoveIfOwn();
        Notes.ClaudeConnector.Forget();
        try
        {
            Directory.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "godbless", "WebView2"), recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // onbellek kilitliyse kalir; kaldirma surer
        }
    }
}