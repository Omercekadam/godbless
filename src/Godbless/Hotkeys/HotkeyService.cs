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
    public const string DefaultQuickNote = "Ctrl+Alt+N";

    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_NOREPEAT = 0x4000;
    private static readonly string[] Actions = ["hidden", "nextProfile", "focusPanel", "quickNote"];

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public HotkeyService() => CreateHandle(new CreateParams { Parent = new IntPtr(-3) /* HWND_MESSAGE */ });

    public event Action<string>? Pressed;

    public HotkeysStatusEvent Register(string hidden, string nextProfile, string focusPanel, string quickNote)
    {
        UnregisterAll();
        string[] bindings = [hidden, nextProfile, focusPanel, quickNote];
        var ok = new bool[Actions.Length];
        for (var i = 0; i < Actions.Length; i++)
        {
            ok[i] = HotkeyParser.TryParse(bindings[i], out var hotkey)
                    && RegisterHotKey(Handle, i + 1, (uint)hotkey.Modifiers | MOD_NOREPEAT, (uint)hotkey.VirtualKey);
        }
        return new HotkeysStatusEvent(ok[0], ok[1], ok[2], ok[3]);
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
            if (id >= 1 && id <= Actions.Length) Pressed?.Invoke(Actions[id - 1]);
            return;
        }
        base.WndProc(ref m);
    }

    private void UnregisterAll()
    {
        for (var id = 1; id <= Actions.Length; id++) UnregisterHotKey(Handle, id);
    }
}
