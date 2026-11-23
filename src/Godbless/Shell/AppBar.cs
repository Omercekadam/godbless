using System.Runtime.InteropServices;
using Godbless.Core.Shell;
using static Godbless.Shell.NativeMethods;

namespace Godbless.Shell;

// Serit modunda panelin ekran kenarinda kendine yer ayirmasi (gorev cubugu gibi).
// Uygulama kapanirken mutlaka Remove cagrilir; yoksa ayrilan alan bos kalir.
internal sealed class AppBar(IntPtr hwnd, int callbackMessage)
{
    public bool Registered { get; private set; }

    public Rect SetPosition(ShellEdge edge, Rect desired)
    {
        var data = Data();
        if (!Registered)
        {
            SHAppBarMessage(ABM_NEW, ref data);
            Registered = true;
        }

        data.uEdge = edge == ShellEdge.Right ? ABE_RIGHT : ABE_LEFT;
        data.rc = new RECT { Left = desired.X, Top = desired.Y, Right = desired.X + desired.Width, Bottom = desired.Y + desired.Height };
        SHAppBarMessage(ABM_QUERYPOS, ref data);

        // Windows kenari kaydirmis olabilir; genislik korunur.
        if (edge == ShellEdge.Right) data.rc.Left = data.rc.Right - desired.Width;
        else data.rc.Right = data.rc.Left + desired.Width;
        SHAppBarMessage(ABM_SETPOS, ref data);

        return ScreenSource.ToRect(data.rc);
    }

    public void Remove()
    {
        if (!Registered) return;
        var data = Data();
        SHAppBarMessage(ABM_REMOVE, ref data);
        Registered = false;
    }

    // Windows Gezgini yeniden basladi: kayit kayboldu, bir sonraki SetPosition yeniden kaydeder.
    public void Forget() => Registered = false;

    private APPBARDATA Data() => new() { cbSize = Marshal.SizeOf<APPBARDATA>(), hWnd = hwnd, uCallbackMessage = callbackMessage };
}
