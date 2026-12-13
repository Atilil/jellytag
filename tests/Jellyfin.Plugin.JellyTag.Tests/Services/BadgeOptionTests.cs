using Jellyfin.Plugin.JellyTag.Configuration;
using Jellyfin.Plugin.JellyTag.Services;

namespace Jellyfin.Plugin.JellyTag.Tests.Services;

public class BadgeOptionTests
{
    private static BadgePanel Hdr(params string[] ticked) => new() { Type = BadgeCategory.Hdr, EnabledBadges = ticked.ToList() };

    // #68: one "Dolby Vision profile" option covers the badge key of every profile.
    [Theory]
    [InlineData("dvp5")]
    [InlineData("dvp8.1")]
    [InlineData("dvp10.4")]
    public void DvProfileOption_ShowsEveryProfile(string badgeKey)
    {
        Assert.True(ImageOverlayService.IsBadgeOptionTicked(badgeKey, Hdr("dv", "dvprofile")));
        Assert.False(ImageOverlayService.IsBadgeOptionTicked(badgeKey, Hdr("dv")));
    }

    [Fact]
    public void DvProfileOption_DoesNotShowDolbyVision()
    {
        Assert.False(ImageOverlayService.IsBadgeOptionTicked("dv", Hdr("dvprofile")));
    }
}
