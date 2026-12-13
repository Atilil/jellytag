using Jellyfin.Plugin.JellyTag.Configuration;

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
        Assert.True(Hdr("dv", "dvprofile").IsOptionTicked(badgeKey));
        Assert.False(Hdr("dv").IsOptionTicked(badgeKey));
    }

    [Fact]
    public void DvProfileOption_DoesNotShowDolbyVision()
    {
        Assert.False(Hdr("dvprofile").IsOptionTicked("dv"));
    }
}
