using Godbless.Core.Shortcuts;

namespace Godbless.Tests.Shortcuts;

public sealed class IconSizesTests
{
    [Fact]
    public void Shortcut_logos_are_large_enough_for_tiles()
    {
        Assert.Equal(128, IconSizes.For("shortcut:k3"));
        Assert.Equal(32, IconSizes.For("5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App"));
    }
}
