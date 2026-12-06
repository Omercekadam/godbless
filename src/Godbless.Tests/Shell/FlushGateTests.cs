using Godbless.Core.Shell;

namespace Godbless.Tests.Shell;

public sealed class FlushGateTests
{
    [Fact]
    public void Without_ui_runs_then_immediately()
    {
        var asked = 0;
        var done = 0;
        var gate = new FlushGate(() => asked++);
        gate.Request(uiReady: false, () => done++);
        Assert.Equal((0, 1), (asked, done));
        Assert.False(gate.Pending);
    }

    [Fact]
    public void Waits_for_ui_once_and_is_reusable()
    {
        var asked = 0;
        var done = 0;
        var gate = new FlushGate(() => asked++);
        gate.Request(uiReady: true, () => done++);
        Assert.Equal((1, 0), (asked, done));
        Assert.True(gate.Pending);
        gate.UiDone();
        gate.UiDone();
        Assert.Equal(1, done);

        gate.Request(uiReady: true, () => done += 10);
        gate.TimedOut();
        gate.UiDone();
        Assert.Equal(11, done);
        Assert.Equal(2, asked);
    }

    [Fact]
    public void Second_request_while_pending_replaces_then_without_asking_again()
    {
        var asked = 0;
        var log = new List<string>();
        var gate = new FlushGate(() => asked++);
        gate.Request(true, () => log.Add("a"));
        gate.Request(true, () => log.Add("b"));
        gate.UiDone();
        Assert.Equal(["b"], log);
        Assert.Equal(1, asked);
    }
}
