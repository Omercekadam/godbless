using System.Net;
using Godbless.Core.Calendar;

namespace Godbless.Tests.Calendar;

public class CalendarFeedsTests
{
    private static string Reverse(string s) => new(s.Reverse().ToArray());
    private static CalendarFeeds New() => new(Reverse, Reverse);
    private static Uri Google(int i) => new($"https://calendar.google.com/calendar/ical/a{i}/private-gizli/basic.ics");

    [Fact]
    public void Feeds_survive_a_restart_and_the_address_is_not_stored_in_the_clear()
    {
        var a = New();
        var feed = a.Add(Google(1), "google", "Dersler")!;
        var json = a.Save();
        Assert.DoesNotContain("private-gizli", json);
        var b = New();
        b.Load(json);
        Assert.Equal(feed, Assert.Single(b.Items));
        Assert.Equal(Google(1), b.AddressOf(b.Items[0]));
    }

    [Fact]
    public void Same_address_is_added_once_and_there_is_a_limit()
    {
        var f = New();
        for (var i = 0; i < CalendarFeeds.Max; i++) Assert.NotNull(f.Add(Google(i), "google", null));
        Assert.Null(f.Add(Google(99), "google", null));
        Assert.True(f.Remove(f.Items[0].Id));
        Assert.Null(f.Add(Google(1), "google", null));
        Assert.NotNull(f.Add(Google(99), "google", null));
    }

    [Fact]
    public void Colors_differ_and_an_email_is_not_used_as_the_name()
    {
        var f = New();
        var a = f.Add(Google(1), "google", "ornek@gmail.com")!;
        var b = f.Add(new Uri("https://p1-caldav.icloud.com/published/2/x"), "apple", null)!;
        Assert.Equal(("Google Takvim", "Apple Takvim"), (a.Name, b.Name));
        Assert.NotEqual(a.Color, b.Color);
        f.NextColor(a.Id);
        Assert.Equal(a.Color + 1, f.Items[0].Color);
    }

    [Theory]
    [InlineData("bozuk")]
    [InlineData("{}")]
    [InlineData("""{"version":1,"items":[{"id":"kotu","source":"google","name":"x","color":0,"secret":"x"}]}""")]
    [InlineData("""{"version":1,"items":[{"id":"0123456789ab","source":"google","name":"x","color":0,"secret":"baska-hesap"}]}""")]
    public void Broken_files_load_as_empty(string json)
    {
        var f = New();
        f.Load(json);
        Assert.Empty(f.Items);
    }

    private sealed class Fake(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<string> Seen { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            Seen.Add(r.RequestUri!.Host);
            return Task.FromResult(answer(r));
        }
    }

    private static HttpResponseMessage Redirect(string to) => new(HttpStatusCode.Found) { Headers = { Location = new Uri(to) } };

    [Fact]
    public async Task Redirects_only_go_to_known_services()
    {
        var apple = new Uri("https://www.icloud.com/published/2/x");
        var ok = new Fake(r => r.RequestUri!.Host == "www.icloud.com" ? Redirect("https://p1-caldav.icloud.com/published/2/x") : new(HttpStatusCode.OK) { Content = new StringContent("BEGIN") });
        using (var f = new CalendarFetcher(ok)) Assert.Equal(new FetchResult("ok", "BEGIN"), await f.GetAsync(apple, null, default));

        var bad = new Fake(_ => Redirect("https://127.0.0.1/published/2/x"));
        using (var f = new CalendarFetcher(bad)) Assert.Equal("gone", (await f.GetAsync(apple, null, default)).Status);
        Assert.Equal(["www.icloud.com"], bad.Seen);

        using (var f = new CalendarFetcher(new Fake(_ => Redirect("https://www.icloud.com/published/2/x")))) Assert.Equal("network", (await f.GetAsync(apple, null, default)).Status);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "gone")]
    [InlineData(HttpStatusCode.InternalServerError, "network")]
    [InlineData(HttpStatusCode.NotModified, "same")]
    public async Task Status_codes_are_mapped(HttpStatusCode code, string status)
    {
        using var f = new CalendarFetcher(new Fake(_ => new(code)));
        Assert.Equal(status, (await f.GetAsync(Google(1), "\"e\"", default)).Status);
    }

    [Fact]
    public async Task Connection_errors_and_huge_files_are_network_errors()
    {
        using var down = new CalendarFetcher(new Fake(_ => throw new HttpRequestException("yok")));
        Assert.Equal("network", (await down.GetAsync(Google(1), null, default)).Status);
        using var huge = new CalendarFetcher(new Fake(_ => new(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[CalendarFetcher.MaxBytes + 1]) }));
        Assert.Equal("network", (await huge.GetAsync(Google(1), null, default)).Status);
    }
}
