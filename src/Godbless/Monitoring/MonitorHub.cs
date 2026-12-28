using Godbless.Core.Bridge;
using Godbless.Core.Logging;
using Godbless.Shell;

namespace Godbless.Monitoring;

// Faz 2 izleyicileri tek bir 1 sn'lik dongude: arayuz yalnizca gorunen modullerin verisini ister (monitor.set).
// Oyun modunda araliklar uzar (spec 3.3, 7): sistem 2 sn / 1 sn, hiz 2 / 1 sn, ping 10 / 5 sn,
// en cok kullananlar 5 sn, yayinda gostergesi ve Claude oturumlari 2 sn (yalnizca degisince gonderilir).
internal sealed class MonitorHub : IDisposable
{
    private readonly IEventSink _events;
    private readonly RollingLog _log;
    private readonly Func<bool> _isGame;
    private readonly SystemReader _system = new();
    private readonly NetworkReader _network = new();
    private readonly LogThrottle _throttle = new(TimeSpan.FromMinutes(5));
    private readonly CancellationTokenSource _cts = new();
    private readonly Lock _lock = new();
    private MonitorSetCommand _want = new(false, false, false, false, false, false, false);
    private string? _lastPrivacy;
    private string? _lastClaude;
    private Task? _ping;
    private long _tick;
    private IReadOnlyList<Core.Monitoring.TopProcess>? _top;

    public MonitorHub(IEventSink events, RollingLog log, Func<bool> isGame)
    {
        _events = events;
        _log = log;
        _isGame = isGame;
        _ = Task.Run(() => LoopAsync(_cts.Token));
    }

    public void Set(MonitorSetCommand want)
    {
        lock (_lock)
        {
            if (!want.Top) _system.ResetTop();
            // Yeni acilan izleyici ilk turda hemen gondersin.
            if (want.Privacy && !_want.Privacy) _lastPrivacy = null;
            if (want.Claude && !_want.Claude) _lastClaude = null;
            _want = want;
        }
    }

    // Arayuz yeniden yuklendi: durum yalnizca degisince gonderildigi icin son degerler unutulur.
    public void OnUiReady()
    {
        lock (_lock)
        {
            _lastPrivacy = null;
            _lastClaude = null;
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _system.Dispose();
        _network.Dispose();
    }

    private async Task LoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false))
            {
                _tick++;
                MonitorSetCommand want;
                lock (_lock) want = _want;
                var game = _isGame();
                var slow = game ? 2 : 1;
                try
                {
                    if (want.System && _tick % slow == 0) SendSystem(want.Top && _tick % 5 == 0);
                    if (want.Network) Network(game);
                    if (want.Privacy && _tick % 2 == 0) SendPrivacy();
                    if (want.Claude && _tick % 2 == 0) SendClaude();
                }
                catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
                {
                    if (_throttle.Allow(ex.GetType().Name, DateTimeOffset.Now)) _log.Error("Izleyici okunamadi", ex);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // kapanis
        }
    }

    private void SendSystem(bool readTop)
    {
        var cpu = _system.ReadCpu();
        var (used, total) = SystemReader.ReadRam();
        if (readTop) _top = _system.ReadTop(DateTimeOffset.Now) ?? _top;
        lock (_lock) if (!_want.Top) _top = null;
        _events.Send("system.stats", new SystemStatsEvent(cpu, used, total, _system.ReadGpu(), SystemReader.UptimeSec, _top));
    }

    private void Network(bool game)
    {
        var now = DateTimeOffset.Now;
        var pingEvery = game ? 10 : 5;
        if (_tick % pingEvery == 1 && (_ping is null || _ping.IsCompleted))
            _ping = _network.PingAsync(now);
        if (_tick % (game ? 2 : 1) != 0) return;
        var rate = _network.ReadRate(now);
        _events.Send("network.stats", new NetworkStatsEvent(
            _network.GatewayMs, _network.InternetMs, _network.InternetAvgMs, _network.InternetLoss, rate?.DownBps, rate?.UpBps));
    }

    private void SendPrivacy()
    {
        var mic = PrivacyReader.InUse("microphone");
        var cam = PrivacyReader.InUse("webcam");
        var key = string.Join('|', mic) + "#" + string.Join('|', cam);
        lock (_lock)
        {
            if (key == _lastPrivacy) return;
            _lastPrivacy = key;
        }
        _events.Send("privacy.inUse", new PrivacyInUseEvent(mic, cam));
    }

    private void SendClaude()
    {
        var items = ClaudeSessionsReader.Read();
        var key = string.Join('|', items.Select(s => $"{s.Id}:{s.Status}:{s.Since}:{s.Project}"));
        lock (_lock)
        {
            if (key == _lastClaude) return;
            _lastClaude = key;
        }
        _events.Send("claude.sessions", new ClaudeSessionsEvent(items));
    }
}
