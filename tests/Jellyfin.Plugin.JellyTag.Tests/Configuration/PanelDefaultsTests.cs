using Jellyfin.Plugin.JellyTag.Configuration;
using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.JellyTag.Tests.Configuration;

public class PanelDefaultsTests
{
    [Theory]
    [InlineData(ImageType.Primary, 15)]
    [InlineData(ImageType.Thumb, 10)]
    [InlineData(ImageType.Backdrop, 10)]
    [InlineData(ImageType.Logo, 15)]
    public void EveryCategory_HasADefault_SizedForTheImageType(ImageType imageType, int size)
    {
        var defaults = PanelDefaults.For(imageType);

        Assert.Equal(Enum.GetValues<BadgeCategory>().Order(), defaults.Panels.Keys.Order());
        Assert.All(defaults.Panels, p => Assert.Equal(p.Key, p.Value.Type));
        Assert.Equal(size, defaults.Panels[BadgeCategory.Resolution].SizePercent);
        Assert.Equal(size, defaults.Panels[BadgeCategory.Library].SizePercent);
    }

    [Fact]
    public void AudioPanel_StartsOnHighest()
    {
        Assert.Equal(BadgeDisplayMode.Highest, PanelDefaults.For(ImageType.Primary).Panels[BadgeCategory.Audio].ShowMode);
    }

    // Panels that are off in a fresh installation still get their own defaults.
    [Fact]
    public void OptionalPanels_KeepTheirOwnDefaults()
    {
        var panels = PanelDefaults.For(ImageType.Primary).Panels;

        Assert.Equal(BadgeStyle.Text, panels[BadgeCategory.Runtime].Style);
        Assert.Equal(new[] { "runtime" }, panels[BadgeCategory.Runtime].EnabledBadges);
        Assert.Equal(BadgeDisplayMode.All, panels[BadgeCategory.Rating].ShowMode);
        Assert.Equal(BadgeStyle.Text, panels[BadgeCategory.Library].Style);
    }

    [Fact]
    public void Zone_IsTheFreshInstallationZone_WithoutPanels()
    {
        var zone = PanelDefaults.For(ImageType.Thumb).Zone;

        Assert.Equal(ZoneDirection.Vertical, zone.Direction);
        Assert.Equal(2.5f, zone.MarginXPercent);
        Assert.Empty(zone.Lines);
    }
}
