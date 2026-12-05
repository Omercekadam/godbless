using Godbless.Core.Monitoring;

namespace Godbless.Tests.Monitoring;

public sealed class ClaudeSessionsTests
{
    [Fact]
    public void Idle_live_session_is_waiting_for_the_user()
    {
        var json = """{"pid":42,"sessionId":"abc","cwd":"C:\\Users\\u\\Documents\\godbless","status":"idle","statusUpdatedAt":1700,"messages":"yok sayilir"}""";

        Assert.Equal(new ClaudeSession("abc", "godbless", "idle", 1700), ClaudeSessions.Parse(json, pid => pid == 42));
    }

    [Fact]
    public void Session_name_wins_over_folder()
    {
        var json = """{"pid":1,"sessionId":"s","cwd":"C:\\x\\y","name":"Faz 2","status":"waiting","statusUpdatedAt":5}""";

        Assert.Equal("Faz 2", ClaudeSessions.Parse(json, _ => true)!.Project);
        Assert.Equal("waiting", ClaudeSessions.Parse(json, _ => true)!.Status);
    }

    [Theory]
    [InlineData("""{"pid":1,"status":"busy"}""")]
    [InlineData("""{"pid":1,"status":"something-new"}""")]
    [InlineData("""{"status":"idle"}""")]
    [InlineData("""[1,2]""")]
    [InlineData("""{bozuk""")]
    public void Busy_unknown_or_malformed_files_are_skipped(string json)
    {
        Assert.Null(ClaudeSessions.Parse(json, _ => true));
    }

    [Fact]
    public void Dead_process_is_skipped()
    {
        Assert.Null(ClaudeSessions.Parse("""{"pid":9,"status":"idle"}""", _ => false));
    }
}
