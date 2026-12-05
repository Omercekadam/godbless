using Godbless.Core.Shell;

namespace Godbless.Tests.Shell;

// Inceleme M6: cikista arayuzun bekleyen kayitlari gondermesi icin kisa el sikisma.
public sealed class ExitHandshakeTests
{
    private int _asked;
    private int _exited;

    private ExitHandshake Make() => new(() => _asked++, () => _exited++);

    [Fact]
    public void Without_ui_exits_at_once()
    {
        var h = Make();

        h.Request(uiReady: false);

        Assert.Equal(0, _asked);
        Assert.Equal(1, _exited);
    }

    [Fact]
    public void With_ui_asks_and_exits_when_ui_is_ready()
    {
        var h = Make();

        h.Request(uiReady: true);
        Assert.Equal(1, _asked);
        Assert.Equal(0, _exited);

        h.UiDone();
        Assert.Equal(1, _exited);
    }

    [Fact]
    public void Timeout_exits_when_ui_never_answers()
    {
        var h = Make();
        h.Request(uiReady: true);

        h.TimedOut();

        Assert.Equal(1, _exited);
    }

    [Fact]
    public void Exits_only_once_and_ignores_repeats()
    {
        var h = Make();
        h.Request(uiReady: true);
        h.Request(uiReady: true);
        h.UiDone();
        h.TimedOut();
        h.UiDone();

        Assert.Equal(1, _asked);
        Assert.Equal(1, _exited);
    }

    [Fact]
    public void Ui_answer_without_request_does_nothing()
    {
        var h = Make();

        h.UiDone();
        h.TimedOut();

        Assert.Equal(0, _exited);
    }
}
