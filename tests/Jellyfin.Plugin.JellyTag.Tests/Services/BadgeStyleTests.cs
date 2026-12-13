using Jellyfin.Plugin.JellyTag.Configuration;
using Jellyfin.Plugin.JellyTag.Services;
using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.JellyTag.Tests.Services;

public class BadgeStyleTests
{
    private static readonly MediaStream DolbyVision81 = new()
    {
        Type = MediaStreamType.Video,
        ColorTransfer = "smpte2084",
        ColorSpace = "bt2020nc",
        ColorPrimaries = "bt2020",
        DvProfile = 8,
        DvBlSignalCompatibilityId = 1,
        RpuPresentFlag = 1,
        BlPresentFlag = 1
    };

    private static BadgeInfo DvProfileBadge() =>
        QualityDetectionService.DetectHdr(DolbyVision81).Single(b => b.DisplayText == "DV P8.1");

    // #68: the config page stores a color override per profile ("dvp8.1").
    [Fact]
    public void DvProfileBadge_UsesTheColorsOfItsProfile()
    {
        var panel = new BadgePanel
        {
            Type = BadgeCategory.Hdr,
            TextBgColor = "#000000",
            TextColor = "#FFFFFF",
            BadgeTypeOverrides = [new() { BadgeKey = "dvp8.1", BgColor = "#112233", TextColor = "#445566" }]
        };

        var style = ImageOverlayService.ResolveBadgeStyle(DvProfileBadge(), panel);

        Assert.Equal("#112233", style.bg);
        Assert.Equal("#445566", style.text);
    }
}
