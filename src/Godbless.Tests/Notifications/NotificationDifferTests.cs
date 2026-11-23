using Godbless.Core.Notifications;

namespace Godbless.Tests.Notifications;

public sealed class NotificationDifferTests
{
    private static RawNotification N(uint id, string aumid = "wa!App", string text = "mesaj") =>
        new(id, aumid, "WhatsApp", "ToastGeneric", ["Kişi", text], DateTimeOffset.UnixEpoch);

    [Fact]
    public void First_update_returns_null_and_fills_snapshot()
    {
        var differ = new NotificationDiffer("godbless.panel");

        Assert.Null(differ.Update([N(1), N(2)]));
        Assert.Equal([1u, 2u], differ.Snapshot.Select(n => n.Id));
    }

    [Fact]
    public void Add_and_remove_in_same_update_are_one_tick()
    {
        var differ = new NotificationDiffer("godbless.panel");
        differ.Update([N(1)]);

        var tick = differ.Update([N(2)]);

        Assert.NotNull(tick);
        Assert.Equal([2u], tick.Added.Select(n => n.Id));
        Assert.Equal([1u], tick.Removed);
        Assert.Equal([2u], differ.Snapshot.Select(n => n.Id));
    }

    [Fact]
    public void No_change_returns_null()
    {
        var differ = new NotificationDiffer("godbless.panel");
        differ.Update([N(1)]);

        Assert.Null(differ.Update([N(1)]));
    }

    [Fact]
    public void Own_notifications_are_filtered()
    {
        var differ = new NotificationDiffer("godbless.panel");
        differ.Update([N(1)]);

        var tick = differ.Update([N(1), N(5, aumid: "godbless.panel")]);

        Assert.Null(tick);
        Assert.DoesNotContain(differ.Snapshot, n => n.Aumid == "godbless.panel");
    }

    [Fact]
    public void Changed_content_with_same_id_is_not_a_change()
    {
        var differ = new NotificationDiffer("godbless.panel");
        differ.Update([N(1, text: "ilk")]);

        Assert.Null(differ.Update([N(1, text: "degisti")]));
    }

    [Fact]
    public void Known_aumids_are_thread_safe_set()
    {
        var known = new KnownAumids();
        Parallel.For(0, 1000, i => known.Add($"app{i % 10}"));

        Assert.True(known.Contains("app3"));
        Assert.False(known.Contains("yok"));
    }
}
