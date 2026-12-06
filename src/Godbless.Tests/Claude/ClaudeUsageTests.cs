using Godbless.Core.Claude;
using Godbless.Core.Notify;

namespace Godbless.Tests.Claude;

public sealed class ClaudeUsageTests
{
    [Fact]
    public void Reads_only_rate_limits_and_model_name()
    {
        var json = """
            {"session_id":"x","transcript_path":"C:/gizli.jsonl","model":{"id":"claude-opus","display_name":"Opus"},
             "rate_limits":{"five_hour":{"used_percentage":42.37,"resets_at":1765000000},"seven_day":{"used_percentage":18,"resets_at":1765500000}}}
            """;

        var usage = ClaudeUsage.FromStatusLine(json, out var model);

        Assert.Equal(new ClaudeUsage(new UsageWindow(42.4, 1765000000), new UsageWindow(18, 1765500000)), usage);
        Assert.Equal("Opus", model);
        Assert.Equal("Opus · 5 sa %42 · hafta %18", usage!.StatusText(model));
    }

    [Fact]
    public void Missing_windows_and_api_key_accounts_are_empty()
    {
        var usage = ClaudeUsage.FromStatusLine("""{"model":{"display_name":"Sonnet"}}""", out _);
        Assert.True(usage!.IsEmpty);
        Assert.Null(ClaudeUsage.FromStatusLine("{bozuk", out _));
    }

    [Fact]
    public void Milliseconds_and_iso_reset_times_are_normalized()
    {
        var a = ClaudeUsage.FromStatusLine("""{"rate_limits":{"five_hour":{"used_percentage":5,"resets_at":1765000000000}}}""", out _);
        var b = ClaudeUsage.FromStatusLine("""{"rate_limits":{"seven_day":{"used_percentage":150,"resets_at":"2025-12-06T10:00:00Z"}}}""", out _);

        Assert.Equal(1765000000, a!.FiveHour!.ResetsAt);
        Assert.Equal(100, b!.SevenDay!.UsedPercentage);
        Assert.Equal(DateTimeOffset.Parse("2025-12-06T10:00:00Z").ToUnixTimeSeconds(), b.SevenDay.ResetsAt);
    }

    [Fact]
    public void Wire_round_trips_and_is_not_confused_with_notify()
    {
        var usage = new ClaudeUsage(new UsageWindow(10, 1), null);
        var wire = usage.ToWire();

        Assert.Equal(usage, ClaudeUsage.FromWire(wire));
        Assert.Null(NotifyRequest.FromWire(wire));
        Assert.Null(ClaudeUsage.FromWire(NotifyRequest.Create("a", "b", null).ToWire()));
    }
    [Fact]
    public void Oauth_usage_response_is_mapped()
    {
        var json = """
            {"five_hour":{"utilization":37.0,"resets_at":"2025-12-06T15:00:00.123+00:00"},
             "seven_day":{"utilization":12.5,"resets_at":null},"seven_day_opus":null,"extra":{"x":1}}
            """;

        var usage = ClaudeUsage.FromOAuthUsage(json);

        Assert.Equal(37, usage!.FiveHour!.UsedPercentage);
        Assert.Equal(DateTimeOffset.Parse("2025-12-06T15:00:00Z").ToUnixTimeSeconds(), usage.FiveHour.ResetsAt);
        Assert.Equal(new UsageWindow(12.5, null), usage.SevenDay);
        Assert.Null(ClaudeUsage.FromOAuthUsage("[]"));
        Assert.True(ClaudeUsage.FromOAuthUsage("{}")!.IsEmpty);
    }

    [Fact]
    public void Credentials_yield_only_access_token_and_expiry()
    {
        var token = ClaudeUsage.ReadOAuthToken("""{"claudeAiOauth":{"accessToken":"abc","refreshToken":"r","expiresAt":1765000000000}}""");
        Assert.Equal(("abc", 1765000000000L), token);
        Assert.Null(ClaudeUsage.ReadOAuthToken("""{"claudeAiOauth":{"refreshToken":"r"}}"""));
        Assert.Null(ClaudeUsage.ReadOAuthToken("bozuk"));
    }
}
