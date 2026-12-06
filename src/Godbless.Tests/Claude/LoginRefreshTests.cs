using Godbless.Core.Claude;

namespace Godbless.Tests.Claude;

public sealed class LoginRefreshTests
{
    private const long Now = 1_765_000_000_000;
    private static readonly long Cool = (long)LoginRefresh.Cooldown.TotalMilliseconds;

    [Fact]
    public void Tries_only_when_known_expiry_has_passed()
    {
        Assert.True(LoginRefresh.ShouldTry(Now - 1, Now, null));
        Assert.True(LoginRefresh.ShouldTry(Now, Now, null));
        Assert.False(LoginRefresh.ShouldTry(Now + 60_000, Now, null));
        Assert.False(LoginRefresh.ShouldTry(0, Now, null)); // bitis bilinmiyor
    }

    [Fact]
    public void Waits_cooldown_between_attempts()
    {
        Assert.False(LoginRefresh.ShouldTry(Now - 1, Now, Now - Cool + 1));
        Assert.True(LoginRefresh.ShouldTry(Now - 1, Now, Now - Cool));
    }

    [Fact]
    public void Refreshed_needs_a_later_future_expiry()
    {
        Assert.True(LoginRefresh.Refreshed(Now - 5, Now + 8 * 3_600_000, Now));
        Assert.False(LoginRefresh.Refreshed(Now - 5, Now - 5, Now));
        Assert.False(LoginRefresh.Refreshed(Now - 5, Now - 1, Now)); // ileri ama yine gecmis
        Assert.False(LoginRefresh.Refreshed(Now - 5, null, Now));
    }

    [Fact]
    public void Finds_local_install_first_then_path_exe_only()
    {
        var local = Path.Combine(@"C:\Users\u", ".local", "bin", "claude.exe");
        Assert.Equal(local, LoginRefresh.FindCli(@"C:\Users\u", @"C:\x", p => p == local || p == @"C:\x\claude.exe"));

        Assert.Equal(@"C:\tools\claude.exe",
            LoginRefresh.FindCli(@"C:\Users\u", @"relative\dir; ;C:\a;C:\tools", p => p is @"C:\tools\claude.exe" or @"relative\dir\claude.exe"));

        Assert.Null(LoginRefresh.FindCli(@"C:\Users\u", null, _ => false));
        Assert.Null(LoginRefresh.FindCli(@"C:\Users\u", @"C:\npm", p => p == @"C:\npm\claude.cmd"));
    }

    [Fact]
    public void Commands_are_fixed_and_cheap()
    {
        Assert.Equal(["auth", "status", "--json"], LoginRefresh.StatusArgs);
        var ping = LoginRefresh.PingArgs;
        Assert.Equal("-p", ping[0]);
        foreach (var flag in new[] { "--safe-mode", "--strict-mcp-config", "--no-session-persistence" }) Assert.Contains(flag, ping);
        Assert.Equal("", ping[ping.ToList().IndexOf("--tools") + 1]);
        Assert.Equal("haiku", ping[ping.ToList().IndexOf("--model") + 1]);
        Assert.DoesNotContain(ping, a => a.Contains("dangerously", StringComparison.Ordinal));
    }
}
