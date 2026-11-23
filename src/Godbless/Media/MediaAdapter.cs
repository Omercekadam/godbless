using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Godbless.Core.Bridge;
using Godbless.Core.Logging;
using Godbless.Core.Media;
using Godbless.Core.Notifications;
using Godbless.Core.Perf;
using Godbless.Shell;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using SessionManager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

namespace Godbless.Media;

// Windows medya oturumlarini (Spotify, tarayici...) olaylarla dinler; yoklama yok.
// Bazi teknikler PhoneBox MediaMonitor.cs'ten uyarlandi (bkz. THIRD-PARTY-NOTICES.md).
internal sealed class MediaAdapter(IEventSink events, KnownAumids known, RollingLog log, Func<PerfSettings> perf) : IDisposable
{
    private const int MaxArtBytes = 200 * 1024;
    private const byte VK_MEDIA_PLAY_PAUSE = 0xB3;

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<string, Tracked> _sessions = new(StringComparer.Ordinal);
    private System.Threading.Timer? _health;
    private SessionManager? _manager;
    private string? _currentId;

    private sealed class Tracked(Session session)
    {
        public Session Session { get; } = session;
        public ArtRetryPolicy Art { get; } = new();
        public MediaStateEvent? LastState { get; set; }
        public string? LastArt { get; set; }
        public string? TrackKey { get; set; }
    }

    // Yonetici bozulursa 30 sn'de bir yeniden istenir.
    public MediaAdapter Start()
    {
        _ = EnsureManagerAsync();
        _health = new System.Threading.Timer(_ =>
        {
            if (_manager is null) _ = EnsureManagerAsync();
        }, null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
        return this;
    }

    public void OnUiReady() => _ = RunGatedAsync(() =>
    {
        foreach (var (id, t) in _sessions)
        {
            if (t.LastState is { } state) events.Send("media.state", state);
            if (t.LastArt is { } art) events.Send("media.art", new MediaArtEvent(id, art));
        }
        return Task.CompletedTask;
    });

    public async Task CommandAsync(MediaCommandCommand command)
    {
        await EnsureManagerAsync();
        await RunGatedAsync(async () =>
        {
            if (!_sessions.TryGetValue(command.SessionId, out var tracked))
            {
                // Oturum yok: oynat/duraklat, kayitli olmayan bir oynaticiyi da uyandirabilen medya tusuna duser.
                if (command.Action == "playPause") TapMediaKey();
                return;
            }

            try
            {
                var s = tracked.Session;
                _ = command.Action switch
                {
                    "next" => await s.TrySkipNextAsync(),
                    "previous" => await s.TrySkipPreviousAsync(),
                    _ => await s.TryTogglePlayPauseAsync(),
                };
            }
            catch (Exception ex) when (ex is COMException or InvalidOperationException)
            {
                log.Warn($"Medya komutu uygulanamadi ({ex.GetType().Name})");
            }
        });
    }

    // Oyun modundan cikinca konumlar guncellensin diye durumlar yeniden gonderilir.
    public void OnPerfChanged(PerfSettings settings)
    {
        if (settings.SendTimeline) _ = RunGatedAsync(SendAllAsync);
    }

    public void Dispose()
    {
        _health?.Dispose();
        _gate.Dispose();
    }

    private async Task<bool> EnsureManagerAsync()
    {
        if (_manager is not null) return true;
        try
        {
            var manager = await SessionManager.RequestAsync();
            manager.SessionsChanged += (_, _) => _ = RunGatedAsync(SyncAsync);
            manager.CurrentSessionChanged += (_, _) => _ = RunGatedAsync(SyncAsync);
            _manager = manager;
            await RunGatedAsync(SyncAsync);
            return true;
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or UnauthorizedAccessException)
        {
            log.Error("Medya yoneticisi alinamadi", ex);
            _manager = null;
            return false;
        }
    }

    private async Task SyncAsync()
    {
        if (_manager is null) return;
        IReadOnlyList<Session> sessions;
        try
        {
            sessions = _manager.GetSessions();
            _currentId = _manager.GetCurrentSession()?.SourceAppUserModelId;
        }
        catch (COMException ex)
        {
            log.Error("Medya oturumlari okunamadi; yonetici yeniden istenecek", ex);
            _manager = null;
            return;
        }

        var ids = sessions.Select(s => s.SourceAppUserModelId).ToHashSet(StringComparer.Ordinal);
        foreach (var gone in _sessions.Keys.Where(id => !ids.Contains(id)).ToList())
        {
            _sessions.Remove(gone);
            events.Send("media.removed", new MediaRemovedEvent(gone));
        }

        foreach (var session in sessions)
        {
            var id = session.SourceAppUserModelId;
            if (_sessions.ContainsKey(id)) continue;
            known.Add(id);
            _sessions[id] = new Tracked(session);
            session.MediaPropertiesChanged += (_, _) => _ = RunGatedAsync(() => SendAsync(id));
            session.PlaybackInfoChanged += (_, _) => _ = RunGatedAsync(() => SendAsync(id));
            session.TimelinePropertiesChanged += (_, _) =>
            {
                if (perf().SendTimeline) _ = RunGatedAsync(() => SendAsync(id));
            };
        }

        await SendAllAsync();
    }

    private async Task SendAllAsync()
    {
        foreach (var id in _sessions.Keys.ToList()) await SendAsync(id);
    }

    private async Task SendAsync(string id)
    {
        if (!_sessions.TryGetValue(id, out var tracked)) return;
        try
        {
            var s = tracked.Session;
            var props = await s.TryGetMediaPropertiesAsync();
            var playback = s.GetPlaybackInfo();
            var timeline = s.GetTimelineProperties();
            var status = MediaStatusMapper.Map((int)playback.PlaybackStatus);
            var durationMs = (long)(timeline.EndTime - timeline.StartTime).TotalMilliseconds;
            long? position = durationMs > 0
                ? MediaTimeline.PositionMs((long)timeline.Position.TotalMilliseconds, timeline.LastUpdatedTime, status == "playing", durationMs, DateTimeOffset.Now)
                : null;

            var state = new MediaStateEvent(id, MediaStatusMapper.FriendlyApp(id), props?.Title ?? string.Empty, props?.Artist ?? string.Empty,
                status, position, durationMs > 0 ? durationMs : null, id == _currentId);
            tracked.LastState = state;
            events.Send("media.state", state);

            var key = $"{id}|{state.Title}|{state.Artist}";
            if (key != tracked.TrackKey)
            {
                tracked.TrackKey = key;
                tracked.LastArt = null;
            }
            if (props?.Thumbnail is { } thumbnail && tracked.Art.ShouldTry(key))
            {
                var art = await ReadArtAsync(thumbnail);
                if (art is not null)
                {
                    tracked.Art.Loaded(key);
                    tracked.LastArt = art;
                    events.Send("media.art", new MediaArtEvent(id, art));
                }
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or ArgumentException)
        {
            // Oturum cagrilar arasinda kapanmis olabilir.
            log.Warn($"Medya durumu okunamadi ({ex.GetType().Name})");
        }
    }

    // Kapak en uzun kenari 128 px olan PNG'ye kucultulur; 200 KB'i asarsa gonderilmez.
    private static async Task<string?> ReadArtAsync(IRandomAccessStreamReference reference)
    {
        using var winStream = await reference.OpenReadAsync();
        using var buffer = new MemoryStream();
        await using (var stream = winStream.AsStreamForRead()) await stream.CopyToAsync(buffer);
        buffer.Position = 0;
        using var source = Image.FromStream(buffer);
        var scale = Math.Min(1.0, 128.0 / Math.Max(source.Width, source.Height));
        using var resized = new Bitmap(source, Math.Max(1, (int)(source.Width * scale)), Math.Max(1, (int)(source.Height * scale)));
        using var output = new MemoryStream();
        resized.Save(output, ImageFormat.Png);
        return output.Length > MaxArtBytes ? null : "data:image/png;base64," + Convert.ToBase64String(output.ToArray());
    }

    private static void TapMediaKey()
    {
        keybd_event(VK_MEDIA_PLAY_PAUSE, 0, 0, UIntPtr.Zero);
        keybd_event(VK_MEDIA_PLAY_PAUSE, 0, 2 /* KEYEVENTF_KEYUP */, UIntPtr.Zero);
    }

    private async Task RunGatedAsync(Func<Task> work)
    {
        await _gate.WaitAsync();
        try
        {
            await work();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            log.Error("Medya islemi basarisiz", ex);
        }
        finally
        {
            _gate.Release();
        }
    }
}
