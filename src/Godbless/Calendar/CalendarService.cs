using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Godbless.Core.Bridge;
using Godbless.Core.Calendar;
using Godbless.Core.Logging;
using Godbless.Core.Store;
using Godbless.Shell;

namespace Godbless.Calendar;

// Bagli takvimleri 15 dakikada bir okur (oyun modunda durur). Adresler diske Windows hesabiyla sifreli yazilir;
// etkinlikler yalnizca bellekte tutulur. Kayda adres, takvim adi ya da etkinlik yazilmaz.
internal sealed class CalendarService : IDisposable
{
    private static readonly TimeSpan Every = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan Retry = TimeSpan.FromMinutes(2);
    private const int PastDays = 62;
    private const int FutureDays = 400;

    private sealed class Entry
    {
        public string Status = "loading";
        public DateTimeOffset? UpdatedAt;
        public DateTimeOffset NextAt = DateTimeOffset.MinValue;
        public string? ETag;
        public string? Text;
        public DateOnly Day;
        public IReadOnlyList<CalendarItem> Items = [];
    }

    private readonly JsonStore _store;
    private readonly IEventSink _events;
    private readonly RollingLog _log;
    private readonly Func<bool> _paused;
    private readonly CalendarFetcher _fetcher = new();
    private readonly LogThrottle _throttle = new(TimeSpan.FromMinutes(30));
    private readonly object _lock = new();
    private readonly CalendarFeeds _feeds = new(Protect, Unprotect);
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _wake = new(0, 1);
    private readonly CancellationTokenSource _life = new();
    private bool _adding;

    public CalendarService(string dataDir, IEventSink events, RollingLog log, Func<bool> paused)
    {
        _store = new JsonStore(dataDir, keys: ["calendars"]);
        _events = events;
        _log = log;
        _paused = paused;
        try
        {
            _feeds.Load(_store.Read("calendars").Json);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error("Takvim listesi okunamadi", ex);
        }
        foreach (var f in _feeds.Items) _entries[f.Id] = new Entry();
        _ = Task.Run(() => LoopAsync(_life.Token));
    }

    public void SendCurrent()
    {
        lock (_lock)
        {
            SendFeeds();
            SendEvents();
        }
    }

    // Once okunur, takvim cikarsa kaydedilir: yanlis yapistirilan adres listede kalmaz.
    public async Task AddAsync(string url)
    {
        if (!CalendarAddress.TryParse(url, out var uri, out var source))
        {
            Result("address");
            return;
        }
        lock (_lock)
        {
            if (_adding) return;
            var refusal = _feeds.Contains(uri) ? "duplicate" : _feeds.Items.Count >= CalendarFeeds.Max ? "full" : null;
            if (refusal is not null)
            {
                Result(refusal);
                return;
            }
            _adding = true;
        }
        try
        {
            var fetched = await _fetcher.GetAsync(uri, null, _life.Token).ConfigureAwait(false);
            if (fetched.Text is not { } text)
            {
                Result(fetched.Status == "gone" ? "gone" : "network");
                return;
            }
            var entry = new Entry();
            if (!Fill(entry, text, out var content))
            {
                Result("content");
                return;
            }
            // Basliksiz takvim ise yaramaz: kullanici gizli adresi kopyalasin.
            if (CalendarAddress.IsPublicGoogle(uri) && content!.OnlyBusy)
            {
                Result("busy");
                return;
            }
            Succeed(entry, fetched.ETag);
            lock (_lock)
            {
                if (_feeds.Add(uri, source, content!.Name) is not { } feed)
                {
                    Result("duplicate");
                    return;
                }
                _entries[feed.Id] = entry;
                Save();
                SendFeeds();
                SendEvents();
            }
            _log.Info($"Takvim baglandi ({source})");
            Result(null);
        }
        catch (OperationCanceledException)
        {
            // kapanis
        }
        finally
        {
            lock (_lock) _adding = false;
        }
    }

    public void Remove(string id)
    {
        lock (_lock)
        {
            if (!_feeds.Remove(id)) return;
            _entries.Remove(id);
            Save();
            Save(); // ikinci yazma .bak'taki eski adresi de siler
            SendFeeds();
            SendEvents();
        }
    }

    public void NextColor(string id)
    {
        lock (_lock)
        {
            if (!_feeds.NextColor(id)) return;
            Save();
            SendFeeds();
        }
    }

    public void Refresh()
    {
        lock (_lock)
        {
            foreach (var e in _entries.Values) e.NextAt = DateTimeOffset.MinValue;
            if (_wake.CurrentCount == 0) _wake.Release();
        }
    }

    public void OpenSite(string source)
    {
        var page = source == "google" ? "https://calendar.google.com/calendar/u/0/r/settings" : "https://www.icloud.com/calendar/";
        try
        {
            Process.Start(new ProcessStartInfo(page) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            _log.Warn("Takvim sayfasi tarayicida acilamadi");
        }
    }

    public void Dispose()
    {
        _life.Cancel();
        _fetcher.Dispose();
    }

    private async Task LoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    if (!_paused()) await TickAsync(ct).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Beklenmeyen hata takvimi oturum boyunca durdurmasin.
                    if (_throttle.Allow("tick", DateTimeOffset.Now)) _log.Error("Takvim yenilenemedi", ex);
                }
                await _wake.WaitAsync(TimeSpan.FromSeconds(30), ct).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // kapanis
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        List<(CalendarFeed Feed, Entry Entry)> due;
        lock (_lock)
        {
            var now = DateTimeOffset.UtcNow;
            due = _feeds.Items.Where(f => _entries[f.Id].NextAt <= now).Select(f => (f, _entries[f.Id])).ToList();
        }
        foreach (var (feed, entry) in due)
        {
            if (_feeds.AddressOf(feed) is not { } uri) continue;
            var fetched = await _fetcher.GetAsync(uri, entry.Text is null ? null : entry.ETag, ct).ConfigureAwait(false);
            var status = fetched.Status;
            // "same": metin ayni; gun dondugunde pencere kaydigi icin yeniden acilir.
            if (status == "same" && entry.Text is { } old && entry.Day != Today) Fill(entry, old, out _);
            if (fetched.Text is { } text && !Fill(entry, text, out _)) status = "gone"; // takvim yerine giris sayfasi vb.
            if (status is "ok" or "same") Succeed(entry, fetched.ETag ?? entry.ETag);
            else
            {
                // Eldeki etkinlikler gosterilmeye devam eder.
                entry.Status = status;
                entry.NextAt = DateTimeOffset.UtcNow + Retry;
                if (_throttle.Allow(feed.Source + status, DateTimeOffset.Now)) _log.Warn($"Takvim okunamadi ({feed.Source}, {status})");
            }
            lock (_lock)
            {
                SendFeeds();
                if (status is "ok" or "same") SendEvents();
            }
        }
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    private static bool Fill(Entry entry, string text, out CalendarContent? content)
    {
        var today = Today;
        content = CalendarReader.Read(text, today.AddDays(-PastDays), today.AddDays(FutureDays), TimeZoneInfo.Local);
        if (content is null) return false;
        entry.Text = text;
        entry.Day = today;
        entry.Items = content.Items;
        return true;
    }

    private static void Succeed(Entry entry, string? etag)
    {
        entry.Status = "ok";
        entry.ETag = etag;
        entry.UpdatedAt = DateTimeOffset.UtcNow;
        entry.NextAt = DateTimeOffset.UtcNow + Every;
    }

    private void Result(string? error) => _events.Send("calendar.addResult", new CalendarAddResultEvent(error));

    private void SendFeeds() => _events.Send("calendar.feeds", new CalendarFeedsEvent(
        _feeds.Items.Select(f => new CalendarFeedView(f.Id, f.Source, f.Name, f.Color, _entries[f.Id].Status, _entries[f.Id].UpdatedAt?.ToUnixTimeMilliseconds())).ToList()));

    private void SendEvents() => _events.Send("calendar.events", new CalendarEventsEvent(
        _feeds.Items.SelectMany(f => _entries[f.Id].Items.Select(i => new CalendarEventView(f.Id, i.Day, i.EndDay, i.Start, i.End, i.Title, i.Place))).ToList()));

    private void Save()
    {
        try
        {
            _store.Write("calendars", _feeds.Save());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error("Takvim listesi yazilamadi", ex);
        }
    }

    private static string Protect(string text) =>
        Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(text), null, DataProtectionScope.CurrentUser));

    private static string? Unprotect(string secret)
    {
        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(secret), null, DataProtectionScope.CurrentUser));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return null;
        }
    }
}
