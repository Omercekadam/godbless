using Godbless.Core.Claude;

namespace Godbless.Tests.Claude;

public sealed class AntigravityTests
{
    [Fact]
    public void Remaining_fractions_become_used_percentages()
    {
        var groups = AntigravityQuota.Parse("""
            {"response":{"groups":[
              {"displayName":"Gemini Models","buckets":[
                {"bucketId":"gemini-weekly","window":"weekly","remainingFraction":0.86248946,"resetTime":"2026-12-30T00:30:03Z"},
                {"bucketId":"gemini-5h","window":"5h","remainingFraction":1,"resetTime":"2026-12-29T00:48:52Z"}]},
              {"displayName":"Claude and GPT models","buckets":[
                {"window":"weekly","remainingFraction":1.0037695},
                {"window":"5h","resetTime":"2026-12-29T00:48:52Z"}]}],
              "description":"x"}}
            """);
        Assert.Equal(
            [
                new AntigravityGroup("Gemini", new UsageWindow(0, 1798505332), new UsageWindow(13.8, 1798590603)),
                new AntigravityGroup("Claude ve GPT", new UsageWindow(100, 1798505332), new UsageWindow(0, null)),
            ],
            groups!);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"response\":[]}")]
    [InlineData("{\"response\":{\"groups\":{}}}")]
    [InlineData("{\"response\":{\"groups\":[1,{\"buckets\":[1,{\"window\":\"5h\"},{\"window\":\"weekly\",\"remainingFraction\":\"x\"},{\"window\":3}]}]}}")]
    public void Unknown_shapes_are_null(string json) => Assert.Null(AntigravityQuota.Parse(json));

    [Fact]
    public void Hub_file_is_validated()
    {
        Assert.Equal(new AntigravityHub(12, 5000, "abc-1"), AntigravityHub.Parse("""{"pid":12,"httpsPort":4999,"httpPort":5000,"lsVersion":"2.36.0","csrfToken":"abc-1"}"""));
        foreach (var bad in new[]
        {
            "", "[]", "{}", """{"pid":0,"httpPort":5000,"csrfToken":"a"}""", """{"pid":1,"httpPort":70000,"csrfToken":"a"}""",
            """{"pid":1,"httpPort":5000,"csrfToken":""}""", """{"pid":1,"httpPort":5000,"csrfToken":"a\r\nX: y"}""", """{"pid":"1","httpPort":5000,"csrfToken":"a"}""",
        })
            Assert.Null(AntigravityHub.Parse(bad));
    }
}
