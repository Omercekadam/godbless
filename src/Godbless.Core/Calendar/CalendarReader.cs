using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;

namespace Godbless.Core.Calendar;

// Bir etkinligin bir tekrari; gunler ve saatler bilgisayarin yerel saatiyle. Tum gun etkinliginde Start/End bostur.
// EndDay son gundur (dahil).
public sealed record CalendarItem(string Day, string EndDay, string? Start, string? End, string Title, string? Place);

public sealed record CalendarContent(string? Name, IReadOnlyList<CalendarItem> Items)
{
    // Google'in herkese acik adresi, takvim "yalnizca musait/mesgul" paylasiliyorsa her basligin yerine "Busy" yazar.
    public bool OnlyBusy => Items.Count > 0 && Items.All(i => i.Title == "Busy");
}

// ICS metnini verilen gun araligindaki etkinliklere cevirir (tekrarlar, istisnalar ve saat dilimleri dahil).
public static class CalendarReader
{
    public const int MaxItems = 3000;
    public const int MaxText = 200;

    // null: metin takvim degil ya da okunamadi.
    public static CalendarContent? Read(string ics, DateOnly from, DateOnly to, TimeZoneInfo zone)
    {
        Ical.Net.Calendar? calendar;
        if (!ics.AsSpan().TrimStart("\uFEFF \r\n").StartsWith("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase)) return null;
        try
        {
            calendar = Ical.Net.Calendar.Load(ics);
        }
        catch (Exception)
        {
            return null; // kutuphane bozuk metinde cesitli hatalar firlatiyor
        }
        if (calendar is null) return null;

        var items = new List<CalendarItem>();
        // Degistirilmis tekrarlar (RECURRENCE-ID) ayni UID'nin ana etkinligiyle birlikte acilmali; bozuk bir
        // etkinlik otekileri dusurmesin diye her UID ayri denenir.
        foreach (var group in calendar.Events.GroupBy(e => e.Uid ?? Guid.NewGuid().ToString()))
        {
            try
            {
                items.AddRange(Expand(group, from, to, zone));
            }
            catch (Exception)
            {
                // okunamayan etkinlik atlanir
            }
        }
        var sorted = items
            .OrderBy(i => i.Day, StringComparer.Ordinal)
            .ThenBy(i => i.Start ?? "", StringComparer.Ordinal)
            .ThenBy(i => i.Title, StringComparer.Ordinal)
            .Take(MaxItems)
            .ToList();
        return new CalendarContent(Clean(calendar.Properties.FirstOrDefault(p => p.Name == "X-WR-CALNAME")?.Value as string), sorted);
    }

    private static IEnumerable<CalendarItem> Expand(IEnumerable<CalendarEvent> events, DateOnly from, DateOnly to, TimeZoneInfo zone)
    {
        var part = new Ical.Net.Calendar();
        foreach (var e in events) part.Events.Add(e);
        // Baslangici araliktan once olup araliga tasan uzun etkinlikler icin biraz geriden baslanir.
        var start = new CalDateTime(from.AddDays(-31));
        foreach (var o in part.GetOccurrences<CalendarEvent>(start).TakeWhile(o => DateOnly.FromDateTime(o.Period.StartTime.Value) <= to.AddDays(1)).Take(MaxItems))
        {
            if (o.Source is not CalendarEvent e || string.Equals(e.Status, "CANCELLED", StringComparison.OrdinalIgnoreCase)) continue;
            if (Convert(o, e, zone) is not { } item) continue;
            if (string.CompareOrdinal(item.EndDay, Key(from)) >= 0 && string.CompareOrdinal(item.Day, Key(to)) <= 0) yield return item;
        }
    }

    private static CalendarItem? Convert(Occurrence o, CalendarEvent e, TimeZoneInfo zone)
    {
        var title = Clean(e.Summary) ?? "(Başlıksız)";
        var place = Clean(e.Location);
        var begin = o.Period.StartTime;
        var end = o.Period.EffectiveEndTime ?? begin;
        if (!begin.HasTime)
        {
            var first = begin.Date;
            var last = end.Date > first ? end.Date.AddDays(-1) : first; // DTEND haric
            return new CalendarItem(Key(first), Key(last), null, null, title, place);
        }
        var b = Local(begin, zone);
        var f = Local(end, zone);
        // Gece yarisinda biten etkinlik ertesi gune tasmaz.
        var lastDay = f > b && f.TimeOfDay == TimeSpan.Zero ? f.AddDays(-1) : f;
        return new CalendarItem(Key(DateOnly.FromDateTime(b)), Key(DateOnly.FromDateTime(lastDay)), b.ToString("HH:mm"), f > b ? f.ToString("HH:mm") : null, title, place);
    }

    // Saat dilimi yazilmamis ("floating") saat oldugu gibi yerel sayilir.
    private static DateTime Local(CalDateTime t, TimeZoneInfo zone) =>
        t.IsFloating ? t.Value : TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(t.AsUtc, DateTimeKind.Utc), zone);

    private static string Key(DateOnly d) => d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static string? Clean(string? text)
    {
        var t = string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return t.Length == 0 ? null : t.Length > MaxText ? t[..MaxText] : t;
    }
}
