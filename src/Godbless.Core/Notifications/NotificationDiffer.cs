namespace Godbless.Core.Notifications;

public sealed record NotificationTick(IReadOnlyList<RawNotification> Added, IReadOnlyList<uint> Removed);

// Bildirim merkezinin art arda iki okumasi arasindaki farki id'lere gore cikarir.
// Ayni turdaki ekleme ve silme tek tick'te gider (arayuzdeki yer degistirme kurali buna dayanir).
public sealed class NotificationDiffer(string ownAumid)
{
    private Dictionary<uint, RawNotification>? _current;

    public IReadOnlyList<RawNotification> Snapshot => _current?.Values.ToList() ?? [];

    // Ilk cagri yalnizca durumu kurar ve null doner.
    public NotificationTick? Update(IReadOnlyList<RawNotification> current)
    {
        var next = current
            .Where(n => n.Aumid != ownAumid)
            .GroupBy(n => n.Id)
            .ToDictionary(g => g.Key, g => g.First());

        if (_current is null)
        {
            _current = next;
            return null;
        }

        var added = next.Values.Where(n => !_current.ContainsKey(n.Id)).ToList();
        var removed = _current.Keys.Where(id => !next.ContainsKey(id)).ToList();
        _current = next;
        return added.Count == 0 && removed.Count == 0 ? null : new NotificationTick(added, removed);
    }
}

public sealed class KnownAumids
{
    private readonly HashSet<string> _set = new(StringComparer.Ordinal);
    private readonly Lock _lock = new();

    public void Add(string aumid)
    {
        if (string.IsNullOrEmpty(aumid)) return;
        lock (_lock) _set.Add(aumid);
    }

    public bool Contains(string aumid)
    {
        lock (_lock) return _set.Contains(aumid);
    }
}
