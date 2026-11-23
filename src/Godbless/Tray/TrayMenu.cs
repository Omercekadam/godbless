using Godbless.Core.Bridge;

namespace Godbless.Tray;

// Sistem tepsisi: profiller, gizli mod, otomatik gecisi duraklat, paneli one getir, ayarlar, cikis.
internal sealed class TrayMenu : IDisposable
{
    private const string BaseTip = "godbless";

    private readonly NotifyIcon _icon;
    private readonly ContextMenuStrip _menu = new();
    private readonly ToolStripMenuItem _hidden = new("Gizli mod");
    private readonly ToolStripMenuItem _pause = new("Otomatik geçişi duraklat") { CheckOnClick = true };
    private readonly ToolStripSeparator _profileSeparator = new();
    private readonly List<ToolStripMenuItem> _profiles = [];

    public TrayMenu(Action<string, string?> onAction, Action<bool> onPause, Action onBringToFront, Action onExit)
    {
        _hidden.Click += (_, _) => onAction("hidden", null);
        _pause.CheckedChanged += (_, _) => onPause(_pause.Checked);
        _menu.Items.Add(_profileSeparator);
        _menu.Items.Add(_hidden);
        _menu.Items.Add(_pause);
        _menu.Items.Add(new ToolStripMenuItem("Paneli öne getir", null, (_, _) => onBringToFront()));
        _menu.Items.Add(new ToolStripMenuItem("Ayarlar", null, (_, _) => onAction("settings", null)));
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(new ToolStripMenuItem("Çıkış", null, (_, _) => onExit()));

        _icon = new NotifyIcon
        {
            Icon = LoadIcon(),
            Text = BaseTip,
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => onBringToFront();
        _onAction = onAction;
    }

    private readonly Action<string, string?> _onAction;

    public void SetProfiles(IReadOnlyList<TrayProfile> items, string activeId)
    {
        foreach (var item in _profiles)
        {
            _menu.Items.Remove(item);
            item.Dispose();
        }
        _profiles.Clear();

        var index = 0;
        foreach (var profile in items)
        {
            var id = profile.Id;
            var item = new ToolStripMenuItem(profile.Name) { Checked = id == activeId };
            item.Click += (_, _) => _onAction("profile", id);
            _menu.Items.Insert(index++, item);
            _profiles.Add(item);
        }
    }

    public void SetHidden(bool on) => _hidden.Checked = on;

    public void SetTip(string? suffix) => _icon.Text = suffix is null ? BaseTip : $"{BaseTip} · {suffix}";

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
    }

    private static Icon LoadIcon()
    {
        using var stream = typeof(TrayMenu).Assembly.GetManifestResourceStream("godbless.ico");
        return stream is null ? SystemIcons.Application : new Icon(stream, SystemInformation.SmallIconSize);
    }
}
