using Godbless.Core.Monitoring;

namespace Godbless.Tests.Monitoring;

public sealed class CapabilityUsageTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
    private static long FileTime(DateTimeOffset t) => t.ToFileTime();

    [Fact]
    public void Running_desktop_app_with_open_session_is_in_use()
    {
        var entries = new[]
        {
            new ConsentEntry(@"C:#Users#u#AppData#Local#Discord#app-1.0#Discord.exe", true, FileTime(Now.AddMinutes(-3)), 0),
            new ConsentEntry(@"C:#Program Files#obs#obs64.exe", true, FileTime(Now.AddMinutes(-3)), FileTime(Now.AddMinutes(-1))),
        };

        Assert.Equal(["Discord"], CapabilityUsage.InUse(entries, exe => exe == "Discord", Now));
    }

    [Fact]
    public void Leftover_entry_of_closed_desktop_app_is_ignored()
    {
        var entries = new[] { new ConsentEntry(@"C:#x#zoom.exe", true, FileTime(Now.AddHours(-30)), 0) };

        Assert.Empty(CapabilityUsage.InUse(entries, _ => false, Now));
    }

    [Fact]
    public void Store_apps_older_than_twelve_hours_are_ignored()
    {
        var entries = new[]
        {
            new ConsentEntry("Microsoft.WindowsCamera_8wekyb3d8bbwe", false, FileTime(Now.AddMinutes(-5)), 0),
            new ConsentEntry("Old.App_abc", false, FileTime(Now.AddHours(-13)), 0),
        };

        Assert.Equal(["WindowsCamera"], CapabilityUsage.InUse(entries, _ => true, Now));
    }
}
