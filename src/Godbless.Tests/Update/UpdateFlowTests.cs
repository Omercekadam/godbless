using Godbless.Core.Bridge;
using Godbless.Core.Update;

namespace Godbless.Tests.Update;

public sealed class UpdateFlowTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    private sealed class FakeFeed : IUpdateFeed
    {
        public bool Supported { get; set; } = true;
        public string Current => "1.1.0";
        public int Fetches;
        public Func<Action, Task<UpdateFound?>> Fetch = _ => Task.FromResult<UpdateFound?>(null);

        public Task<UpdateFound?> FetchAsync(Action downloading)
        {
            Fetches++;
            return Fetch(downloading);
        }
    }

    private readonly FakeFeed _feed = new();
    private readonly List<UpdateStateEvent> _sent = [];
    private readonly List<string> _warnings = [];

    private UpdateFlow Create(bool auto = true) => new(_feed, _sent.Add, _warnings.Add, T0) { Auto = auto };

    [Fact]
    public async Task First_check_after_30_seconds_then_every_6_hours()
    {
        var flow = Create();
        await flow.TickAsync(T0.AddSeconds(29), false);
        Assert.Equal(0, _feed.Fetches);
        await flow.TickAsync(T0.AddSeconds(30), false);
        await flow.TickAsync(T0.AddHours(5), false);
        Assert.Equal(1, _feed.Fetches);
        await flow.TickAsync(T0.AddSeconds(30).AddHours(6), false);
        Assert.Equal(2, _feed.Fetches);
        Assert.Equal("current", flow.Status);
    }

    [Fact]
    public async Task No_check_while_auto_off_or_game_mode_and_runs_when_game_ends()
    {
        var flow = Create(auto: false);
        await flow.TickAsync(T0.AddDays(1), false);
        flow.Auto = true;
        await flow.TickAsync(T0.AddDays(1), true);
        Assert.Equal(0, _feed.Fetches);
        await flow.TickAsync(T0.AddDays(1), false);
        Assert.Equal(1, _feed.Fetches);
    }

    [Fact]
    public async Task Parallel_checks_fetch_once()
    {
        var gate = new TaskCompletionSource<UpdateFound?>();
        _feed.Fetch = _ => gate.Task;
        var flow = Create();
        var first = flow.CheckAsync(T0);
        await flow.CheckAsync(T0);
        await flow.TickAsync(T0.AddDays(1), false);
        Assert.Equal(1, _feed.Fetches);
        gate.SetResult(null);
        await first;
        Assert.Equal("current", flow.Status);
    }

    [Fact]
    public async Task Found_update_goes_downloading_then_ready()
    {
        _feed.Fetch = downloading =>
        {
            downloading();
            return Task.FromResult<UpdateFound?>(new("1.2.0", "## 1.2.0\n- yeni"));
        };
        var flow = Create();
        Assert.False(flow.CanApply);
        await flow.CheckAsync(T0);
        Assert.Equal(["checking", "downloading", "ready"], _sent.Select(e => e.Status));
        Assert.Equal(new UpdateStateEvent("ready", "1.1.0", "1.2.0", "## 1.2.0\n- yeni"), _sent[^1]);
        Assert.True(flow.CanApply);
    }

    [Fact]
    public async Task Failure_is_failed_and_logged_once_until_success()
    {
        _feed.Fetch = _ => Task.FromException<UpdateFound?>(new HttpRequestException("gizli ayrinti"));
        var flow = Create();
        await flow.CheckAsync(T0);
        await flow.CheckAsync(T0);
        Assert.Equal("failed", flow.Status);
        Assert.Equal("Guncelleme denetlenemedi (HttpRequestException)", Assert.Single(_warnings));
        _feed.Fetch = _ => Task.FromResult<UpdateFound?>(null);
        await flow.CheckAsync(T0);
        _feed.Fetch = _ => Task.FromException<UpdateFound?>(new HttpRequestException());
        await flow.CheckAsync(T0);
        Assert.Equal(2, _warnings.Count);
    }

    [Fact]
    public async Task Unsupported_copy_never_fetches()
    {
        _feed.Supported = false;
        var flow = Create();
        await flow.TickAsync(T0.AddDays(1), false);
        await flow.CheckAsync(T0);
        flow.Resend();
        Assert.Equal(0, _feed.Fetches);
        Assert.Equal(new UpdateStateEvent("unsupported", "1.1.0", null), _sent[^1]);
        Assert.False(flow.CanApply);
    }

    [Fact]
    public async Task Ready_stops_further_checks()
    {
        _feed.Fetch = _ => Task.FromResult<UpdateFound?>(new("1.2.0", "## 1.2.0\n- yeni"));
        var flow = Create();
        await flow.CheckAsync(T0);
        await flow.CheckAsync(T0);
        await flow.TickAsync(T0.AddDays(2), false);
        Assert.Equal(1, _feed.Fetches);
        Assert.Equal("ready", flow.Status);
    }
}