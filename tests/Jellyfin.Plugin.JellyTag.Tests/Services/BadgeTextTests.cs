using Jellyfin.Plugin.JellyTag.Configuration;
using Jellyfin.Plugin.JellyTag.Services;

namespace Jellyfin.Plugin.JellyTag.Tests.Services;

// The text a badge shows in a panel with the text style.
public class BadgeTextTests
{
    [Theory]
    [InlineData("4k", "4K")]
    [InlineData("hdr10plus", "HDR10+")]
    [InlineData("dtshdma", "DTS-HD MA")]
    [InlineData("stereo", "STEREO")]
    [InlineData("dvp8.1", "DV P8.1")]
    [InlineData("dvp9", "DV P9")]          // a profile the catalogue does not list
    [InlineData("fra", "FR")]              // languages keep their own texts
    [InlineData("xyz", "XYZ")]
    public void DefaultText(string badgeKey, string expected)
    {
        Assert.Equal(expected, ImageOverlayService.BadgeText(badgeKey, null));
    }

    [Fact]
    public void CustomText_Wins()
    {
        Assert.Equal("UHD", ImageOverlayService.BadgeText("4k", [new BadgeTextOverride { Key = "4k", Text = "UHD" }]));
    }
}
