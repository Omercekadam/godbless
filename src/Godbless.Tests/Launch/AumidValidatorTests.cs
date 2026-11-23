using Godbless.Core.Launch;
using Godbless.Core.Notifications;

namespace Godbless.Tests.Launch;

public sealed class AumidValidatorTests
{
    private const string WhatsApp = "5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App";

    [Fact]
    public void Known_whatsapp_aumid_is_allowed()
    {
        var known = new KnownAumids();
        known.Add(WhatsApp);

        Assert.True(AumidValidator.IsAllowed(WhatsApp, known));
    }

    [Fact]
    public void Valid_but_unknown_is_rejected()
    {
        Assert.False(AumidValidator.IsAllowed("com.squirrel.Discord.Discord", new KnownAumids()));
    }

    [Theory]
    [InlineData("a & calc")]
    [InlineData("..\\x")]
    [InlineData("shell:AppsFolder\\x")]
    [InlineData("a\"b")]
    public void Injection_like_values_are_rejected_even_if_known(string aumid)
    {
        var known = new KnownAumids();
        known.Add(aumid);

        Assert.False(AumidValidator.IsAllowed(aumid, known));
    }

    [Fact]
    public void Empty_is_rejected()
    {
        Assert.False(AumidValidator.IsAllowed(string.Empty, new KnownAumids()));
    }
}
