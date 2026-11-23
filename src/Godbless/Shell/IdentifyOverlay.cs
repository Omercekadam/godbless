using Godbless.Core.Shell;

namespace Godbless.Shell;

// "Ekranlari tani": her ekranin ortasinda 3 sn boyunca o ekranin numarasini gosteren, odak almayan pencere.
internal sealed class IdentifyOverlay : Form
{
    private const int Size2 = 260;

    private IdentifyOverlay(ScreenInfo screen)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = Color.FromArgb(0x1D, 0x20, 0x25);
        var size = (int)(Size2 * screen.Scale);
        Bounds = new Rectangle(
            screen.Bounds.X + (screen.Bounds.Width - size) / 2,
            screen.Bounds.Y + (screen.Bounds.Height - size) / 2,
            size, size);
        Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = screen.Index.ToString(),
            ForeColor = Color.FromArgb(0x7A, 0xA2, 0xF7),
            Font = new Font("Segoe UI", 110, FontStyle.Bold, GraphicsUnit.Pixel),
            TextAlign = ContentAlignment.MiddleCenter,
        });
        var timer = new System.Windows.Forms.Timer { Interval = 3000 };
        timer.Tick += (_, _) =>
        {
            timer.Dispose();
            Close();
        };
        timer.Start();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TOPMOST;
            return cp;
        }
    }

    public static void ShowAll(IEnumerable<ScreenInfo> screens)
    {
        foreach (var screen in screens) new IdentifyOverlay(screen).Show();
    }
}
