using Godbless.Core.Logging;

namespace Godbless.Tests.Logging;

// Inceleme M10: yoklama hatasi saniyede bir kayda yaziliyordu.
public sealed class LogThrottleTests
{
    private static readonly DateTimeOffset T0 = DateTimeOffset.Parse("2026-11-28T00:00:00Z");

    [Fact]
    public void Same_message_is_written_at_most_once_a_minute()
    {
        var throttle = new LogThrottle(TimeSpan.FromMinutes(1));

        Assert.True(throttle.Allow("okuma", T0));
        Assert.False(throttle.Allow("okuma", T0.AddSeconds(1)));
        Assert.False(throttle.Allow("okuma", T0.AddSeconds(59)));
        Assert.True(throttle.Allow("okuma", T0.AddSeconds(60)));
    }

    [Fact]
    public void Different_messages_are_throttled_separately()
    {
        var throttle = new LogThrottle(TimeSpan.FromMinutes(1));

        Assert.True(throttle.Allow("okuma", T0));
        Assert.True(throttle.Allow("atlandi", T0.AddSeconds(1)));
    }
}
