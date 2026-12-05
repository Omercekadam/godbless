namespace Godbless.Core.Game;

// SHQueryUserNotificationState degerleri.
public enum QunsState { NotPresent = 1, Busy = 2, RunningD3DFullScreen = 3, PresentationMode = 4, AcceptsNotifications = 5, QuietTime = 6, App = 7 }

public sealed record GameSignal(QunsState Quns, string? ForegroundProcess, bool CoversMonitor, bool OnPrimary, DateTimeOffset At);

public sealed record GameState(bool Active, string? Process);

// Ana ekranda tam ekran oyun algilama (olcum denemesi #4, spec 5.6).
// Giris: gercek tam ekran ya da (BUSY + ondeki pencere ana ekrani kapliyor + istisna degil).
// Cikis: durum BUSY/RUNNING_D3D disinda kesintisiz exitDelay kalirsa ya da oyun sureci kapanirsa.
public sealed class GameDetector(IEnumerable<string> exceptions, TimeSpan exitDelay)
{
    public static readonly IReadOnlyList<string> DefaultExceptions =
        ["opera", "chrome", "msedge", "firefox", "brave", "vlc", "mpv", "mpc-hc64", "explorer"];

    private HashSet<string> _exceptions = Normalize(exceptions);
    private string? _process;
    private DateTimeOffset? _quietSince;

    public void SetExceptions(IEnumerable<string> processes) => _exceptions = Normalize(processes);

    public GameState Update(GameSignal signal, Func<string, bool> isProcessAlive)
    {
        if (_process is not null)
        {
            if (!isProcessAlive(_process)) return Reset();
            if (signal.Quns is QunsState.Busy or QunsState.RunningD3DFullScreen)
            {
                _quietSince = null;
                return new GameState(true, _process);
            }

            _quietSince ??= signal.At;
            return signal.At - _quietSince >= exitDelay ? Reset() : new GameState(true, _process);
        }

        if (Enters(signal))
        {
            _process = signal.ForegroundProcess;
            _quietSince = null;
            return new GameState(true, _process);
        }
        return new GameState(false, null);
    }

    private bool Enters(GameSignal s)
    {
        if (s.ForegroundProcess is null || !s.OnPrimary) return false;
        if (s.Quns == QunsState.RunningD3DFullScreen) return true;
        return s.Quns == QunsState.Busy && s.CoversMonitor && !_exceptions.Contains(Clean(s.ForegroundProcess));
    }

    private GameState Reset()
    {
        _process = null;
        _quietSince = null;
        return new GameState(false, null);
    }

    private static HashSet<string> Normalize(IEnumerable<string> names) =>
        new(names.Select(Clean), StringComparer.OrdinalIgnoreCase);

    private static string Clean(string name) =>
        name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
}
