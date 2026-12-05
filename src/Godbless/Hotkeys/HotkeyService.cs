using System.Runtime.InteropServices;
using Godbless.Core.Bridge;
using Godbless.Core.Hotkeys;

namespace Godbless.Hotkeys;

// Genel kisayol tuslari: gorunmez yalniz-mesaj penceresine kaydedilir, WM_HOTKEY gelince eylem adi bildirilir.
internal sealed class HotkeyService : NativeWindow, IDisposable
{
    public const string DefaultHidden = "Ctrl+Alt+H";
    public const string DefaultNextProfile = "Ctrl+Alt+P";
    public const string DefaultFocusPanel = "Ctrl+Alt+G";

    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_NOREPEAT = 0x4000;
    private static readonly string[] Actions = ["hidden", "nextProfile", "focusPanel"];

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public HotkeyService() => CreateHandle(new CreateParams { Parent = new IntPtr(-3) /* HWND_MESSAGE */ });

    public event Action<string>? Pressed;

    public HotkeysStatusEvent Register(string hidden, string nextProfile, string focusPanel)
    {
        UnregisterAll();
        string[] bindings = [hidden, nextProfile, focusPanel];
        var ok = new bool[3];
        for (var i = 0; i < 3; i++)
        {
            ok[i] = HotkeyParser.TryParse(bindings[i], out var hotkey)
                    && RegisterHotKey(Handle, i + 1, (uint)hotkey.Modifiers | MOD_NOREPEAT, (uint)hotkey.VirtualKey);
        }
        return new HotkeysStatusEvent(ok[0], ok[1], ok[2]);
    }

    public void Dispose()
    {
        UnregisterAll();
        DestroyHandle();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY)
        {
            var id = (int)m.WParam;
            if (id is >= 1 and <= 3) Pressed?.Invoke(Actions[id - 1]);
            return;
        }
        base.WndProc(ref m);
    }

    private void UnregisterAll()
    {
        for (var id = 1; id <= 3; id++) UnregisterHotKey(Handle, id);
    }
}
