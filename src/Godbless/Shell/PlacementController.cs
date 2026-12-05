using Godbless.Core.Bridge;
using Godbless.Core.Logging;
using Godbless.Core.Shell;
using Microsoft.Win32;

namespace Godbless.Shell;

// Son istenen yerlesimi saklar ve Windows'ta bir sey degisince (ekran, AppBar, DPI, uyanma) yeniden uygular.
internal sealed class PlacementController : IDisposable
{
    private readonly ShellForm _shell;
    private readonly IEventSink _events;
    private readonly RollingLog _log;
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 500 };
    private ShellPlacement? _last;

    public PlacementController(ShellForm shell, IEventSink events, RollingLog log)
    {
        _shell = shell;
        _events = events;
        _log = log;
        Screens = ScreenSource.GetScreens();

        _debounce.Tick += (_, _) =>
        {
            _debounce.Stop();
            OnDisplayChanged();
        };
        _shell.PlacementInvalidated += Schedule;
        SystemEvents.DisplaySettingsChanged += OnSystemDisplayChanged;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    public IReadOnlyList<ScreenInfo> Screens { get; private set; }

    // Panel gorundu / gizlendi (tepsi ipucu dinler).
    public event Action<bool>? VisibilityChanged;

    public ShellPlacement? Current => _last;

    public void Apply(ShellPlacement placement)
    {
        _last = placement;
        Reapply();
    }

    public void SendScreens()
    {
        Screens = ScreenSource.GetScreens();
        _events.Send("display.changed", new DisplayChangedEvent(Screens));
    }

    public void Dispose()
    {
        SystemEvents.DisplaySettingsChanged -= OnSystemDisplayChanged;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        _debounce.Dispose();
    }

    private void Reapply()
    {
        if (_last is null) return;
        // Tam moda geciste kendi AppBar'imiz calisma alanini daraltmasin diye once birakilir.
        if (_last.Layout == ShellLayout.Full) _shell.ReleaseAppBar();
        Screens = ScreenSource.GetScreens();
        var result = PlacementCalculator.Calculate(_last, Screens);
        _shell.ApplyPlacement(result, _last);
        if (!result.Visible) _log.Warn("Panel gizlendi: secili ekran bagli degil");
        _events.Send("shell.status", new ShellStatusEvent(result.Visible, result.HiddenReason));
        VisibilityChanged?.Invoke(result.Visible);
    }

    private void OnDisplayChanged()
    {
        SendScreens();
        Reapply();
    }

    private void Schedule()
    {
        _debounce.Stop();
        _debounce.Start();
    }

    // SystemEvents baska bir is parcaciginda gelebilir; UI is parcacigina gecilir.
    private void OnSystemDisplayChanged(object? sender, EventArgs e) => _shell.BeginInvoke(Schedule);

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode != PowerModes.Resume) return;
        _shell.BeginInvoke(() =>
        {
            _events.Send("power.resumed", new PowerResumedEvent());
            Schedule();
        });
    }
}
