using Godbless.Core.Calendar;

namespace Godbless.Tests.Calendar;

public class CalendarTests
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    [Theory]
    [InlineData("https://calendar.google.com/calendar/ical/ornek%40gmail.com/private-abc/basic.ics", "google")]
    [InlineData("  webcal://p42-caldav.icloud.com/published/2/MTIzNDU2 ", "apple")]
    [InlineData("https://outlook.live.com/owa/calendar/abc/def/cid-1/calendar.ics", "outlook")]
    public void Known_services_are_accepted(string text, string source)
    {
        Assert.True(CalendarAddress.TryParse(text, out var uri, out var s));
        Assert.Equal(source, s);
        Assert.Equal("https", uri.Scheme);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("http://calendar.google.com/calendar/ical/a/private-b/basic.ics")]
    [InlineData("https://calendar.google.com/calendar/embed?src=ornek")]
    [InlineData("https://calendar.google.com/calendar/u/0/r")]
    [InlineData("https://calendar.google.com.kotu.example/calendar/ical/a/b/basic.ics")]
    [InlineData("https://kotuicloud.com/published/2/abc")]
    [InlineData("https://calendar.google.com:8443/calendar/ical/a/b/basic.ics")]
    [InlineData("https://biri@calendar.google.com/calendar/ical/a/b/basic.ics")]
    [InlineData("https://192.168.1.1/calendar.ics")]
    [InlineData("file:///C:/takvim.ics")]
    [InlineData("https://www.google.com/url?q=x.ics")]
    public void Anything_else_is_refused(string? text) => Assert.False(CalendarAddress.TryParse(text, out _, out _));

    private static IReadOnlyList<CalendarItem> Read(string events, string from = "2026-12-01", string to = "2027-12-31") =>
        CalendarReader.Read($"BEGIN:VCALENDAR\r\nVERSION:2.0\r\nPRODID:-//x//x//TR\r\nX-WR-CALNAME:Dersler\r\n{events.ReplaceLineEndings("\r\n")}\r\nEND:VCALENDAR\r\n", DateOnly.Parse(from), DateOnly.Parse(to), Istanbul)!.Items;

    [Fact]
    public void Times_are_converted_to_the_local_zone()
    {
        var items = Read("""
            BEGIN:VEVENT
            UID:1
            DTSTAMP:20261201T000000Z
            DTSTART:20261218T110000Z
            DTEND:20261218T123000Z
            SUMMARY:Fizik\, lab
            LOCATION:B  blok\n204
            END:VEVENT
            BEGIN:VEVENT
            UID:2
            DTSTAMP:20261201T000000Z
            DTSTART;TZID=Europe/London:20270705T220000
            DTEND;TZID=Europe/London:20270705T230000
            SUMMARY:Gece
            END:VEVENT
            """);
        Assert.Equal(new CalendarItem("2026-12-18", "2026-12-18", "14:00", "15:30", "Fizik, lab", "B blok 204"), items[0]);
        // Londra yaz saati (UTC+1) 22:00 = Istanbul 00:00, ertesi gun.
        Assert.Equal(new CalendarItem("2027-07-06", "2027-07-06", "00:00", "01:00", "Gece", null), items[1]);
    }

    [Fact]
    public void All_day_events_end_on_their_last_day()
    {
        var items = Read("""
            BEGIN:VEVENT
            UID:1
            DTSTART;VALUE=DATE:20261224
            DTEND;VALUE=DATE:20261227
            SUMMARY:Gezi
            END:VEVENT
            BEGIN:VEVENT
            UID:2
            DTSTART;VALUE=DATE:20261230
            SUMMARY:Tek gün
            END:VEVENT
            BEGIN:VEVENT
            UID:3
            DTSTART:20261231T200000Z
            DTEND:20261231T210000Z
            SUMMARY:Gece yarısı biter
            END:VEVENT
            """);
        Assert.Equal(["2026-12-24|2026-12-26", "2026-12-30|2026-12-30", "2026-12-31|2026-12-31"], items.Select(i => $"{i.Day}|{i.EndDay}"));
        Assert.Null(items[0].Start);
        Assert.Equal("23:00", items[2].Start);
        Assert.Equal("00:00", items[2].End);
    }

    [Fact]
    public void Repeats_honour_exceptions_moved_and_cancelled_days()
    {
        var items = Read("""
            BEGIN:VEVENT
            UID:ders
            DTSTART;TZID=Europe/Istanbul:20261201T090000
            DTEND;TZID=Europe/Istanbul:20261201T100000
            RRULE:FREQ=WEEKLY;BYDAY=TU,TH;COUNT=6
            EXDATE;TZID=Europe/Istanbul:20261203T090000
            SUMMARY:Ders
            END:VEVENT
            BEGIN:VEVENT
            UID:ders
            RECURRENCE-ID;TZID=Europe/Istanbul:20261208T090000
            DTSTART;TZID=Europe/Istanbul:20261209T130000
            DTEND;TZID=Europe/Istanbul:20261209T140000
            SUMMARY:Ders (taşındı)
            END:VEVENT
            BEGIN:VEVENT
            UID:ders
            RECURRENCE-ID;TZID=Europe/Istanbul:20261210T090000
            DTSTART;TZID=Europe/Istanbul:20261210T090000
            STATUS:CANCELLED
            SUMMARY:Ders
            END:VEVENT
            """);
        Assert.Equal(["2026-12-01 09:00", "2026-12-09 13:00", "2026-12-15 09:00", "2026-12-17 09:00"], items.Select(i => $"{i.Day} {i.Start}"));
    }

    [Fact]
    public void Endless_repeats_stay_inside_the_window()
    {
        var items = Read("""
            BEGIN:VEVENT
            UID:1
            DTSTART;VALUE=DATE:19990731
            RRULE:FREQ=YEARLY
            SUMMARY:Doğum günü
            END:VEVENT
            BEGIN:VEVENT
            UID:2
            DTSTART;TZID=Europe/Istanbul:20200101T080000
            DTEND;TZID=Europe/Istanbul:20200101T081500
            RRULE:FREQ=DAILY
            SUMMARY:İlaç
            END:VEVENT
            """, "2026-12-10", "2026-12-12");
        Assert.Equal(["2026-12-10", "2026-12-11", "2026-12-12"], items.Select(i => i.Day));
        Assert.Contains(Read("""
            BEGIN:VEVENT
            UID:1
            DTSTART;VALUE=DATE:19990731
            RRULE:FREQ=YEARLY
            SUMMARY:Doğum günü
            END:VEVENT
            """), i => i.Day == "2027-07-31");
    }

    [Fact]
    public void Windows_zone_names_and_broken_events_do_not_lose_the_rest()
    {
        var items = Read("""
            BEGIN:VEVENT
            UID:1
            DTSTART;TZID=Turkey Standard Time:20261220T100000
            DTEND;TZID=Turkey Standard Time:20261220T110000
            SUMMARY:Outlook
            END:VEVENT
            BEGIN:VEVENT
            UID:2
            DTSTART;TZID=Uydurma/Bolge:20261221T100000
            SUMMARY:Bilinmeyen bölge
            END:VEVENT
            BEGIN:VEVENT
            UID:3
            DTSTART:20261222T100000
            SUMMARY:Yerel
            END:VEVENT
            """);
        Assert.Contains(items, i => i is { Title: "Outlook", Start: "10:00" });
        Assert.Contains(items, i => i is { Title: "Yerel", Start: "10:00" });
    }

    [Fact]
    public void Free_busy_calendars_are_recognised()
    {
        const string e = "BEGIN:VEVENT\nUID:{0}\nDTSTART:20261217T080000Z\nDTEND:20261217T090000Z\nSUMMARY:{1}\nEND:VEVENT\n";
        CalendarContent Of(params string[] titles) => CalendarReader.Read(
            "BEGIN:VCALENDAR\nVERSION:2.0\n" + string.Concat(titles.Select((t, i) => string.Format(e, i, t))) + "END:VCALENDAR\n", new(2026, 12, 1), new(2026, 12, 31), Istanbul)!;
        Assert.True(Of("Busy", "Busy").OnlyBusy);
        Assert.False(Of("Busy", "deneme").OnlyBusy);
        Assert.False(Of().OnlyBusy);
        Assert.True(CalendarAddress.IsPublicGoogle(new("https://calendar.google.com/calendar/ical/a/public/basic.ics")));
        Assert.False(CalendarAddress.IsPublicGoogle(new("https://calendar.google.com/calendar/ical/a/private-b/basic.ics")));
    }

    [Fact]
    public void Name_is_read_and_other_text_is_refused()
    {
        DateOnly a = new(2026, 12, 1), b = new(2026, 12, 31);
        Assert.Equal("Dersler", CalendarReader.Read("BEGIN:VCALENDAR\nVERSION:2.0\nX-WR-CALNAME:Dersler\nEND:VCALENDAR\n", a, b, Istanbul)?.Name);
        Assert.Null(CalendarReader.Read("<html>giriş yapın</html>", a, b, Istanbul));
        Assert.Null(CalendarReader.Read("", a, b, Istanbul));
    }
}
