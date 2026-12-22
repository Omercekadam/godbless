using Godbless.Core.Notifications;

namespace Godbless.Tests.Notifications;

public sealed class ReadGateTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

    private static List<int> ReadsAt(ReadGate gate, Func<int, long?> stamp, int seconds) =>
        [.. Enumerable.Range(0, seconds).Where(s => gate.Due(stamp(s), T0.AddSeconds(s)))];

    [Fact]
    public void Reads_only_when_the_store_changes_and_once_more_after_it() =>
        Assert.Equal([0, 1, 10, 11], ReadsAt(new ReadGate(), s => s < 10 ? 5 : 6, 25));

    [Fact]
    public void Reads_every_thirty_seconds_even_without_a_change() =>
        Assert.Equal([0, 1, 31, 61], ReadsAt(new ReadGate(), _ => 5, 70));

    [Fact]
    public void Reads_every_time_when_the_store_cannot_be_seen() =>
        Assert.Equal([0, 1, 2, 3, 4], ReadsAt(new ReadGate(), _ => null, 5));

    [Fact]
    public void A_failed_read_is_tried_again()
    {
        var gate = new ReadGate();
        ReadsAt(gate, _ => 5, 5);
        gate.Failed();
        Assert.True(gate.Due(5, T0.AddSeconds(5)));
        Assert.False(gate.Due(5, T0.AddSeconds(6)));
    }

    [Fact]
    public void A_clock_set_back_does_not_stop_reading()
    {
        var gate = new ReadGate();
        ReadsAt(gate, _ => 5, 5);
        Assert.True(gate.Due(5, T0.AddHours(-1)));
    }
}
