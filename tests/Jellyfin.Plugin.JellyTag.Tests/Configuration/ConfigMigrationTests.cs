using System.Text.Json;
using Jellyfin.Plugin.JellyTag.Configuration;
using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.JellyTag.Tests.Configuration;

public class ConfigMigrationTests
{
    // A real 3.3 export, read the way JellyTagController.ImportConfig reads it.
    private static PluginConfiguration LoadFixture(string name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Configuration", "Fixtures", name);
        var config = JsonSerializer.Deserialize<PluginConfiguration>(File.ReadAllText(path))!;
        config.EnsureSubtitlePanels();
        return config;
    }

    private static ProfileImageConfig Migrated(PluginConfiguration config, ImageType type) =>
        ConfigMigration.FromV3(config, userSettings: true).Profiles.Single().Images.Single(i => i.ImageType == type);

    private static BadgeCategory[][] Lines(BadgeZone zone) =>
        zone.Lines.Select(l => l.Panels.Select(p => p.Type).ToArray()).ToArray();

    [Fact]
    public void RealExport_PosterZones()
    {
        var poster = Migrated(LoadFixture("config-3.3.json"), ImageType.Primary);

        Assert.True(poster.Enabled);
        Assert.Equal(
            new[] { BadgePosition.TopLeft, BadgePosition.TopCenter, BadgePosition.BottomCenter },
            poster.Zones.Select(z => z.Position));

        var topLeft = poster.Zones[0];
        Assert.Equal(ZoneDirection.Horizontal, topLeft.Direction);
        Assert.Equal(
            new[] { new[] { BadgeCategory.Resolution }, new[] { BadgeCategory.Hdr }, new[] { BadgeCategory.Codec }, new[] { BadgeCategory.Audio } },
            Lines(topLeft));
        Assert.Equal(0.5f, topLeft.MarginXPercent);
        Assert.Equal(0.5f, topLeft.MarginYPercent);
        Assert.Equal(0f, topLeft.PanelGapPercent);

        Assert.Equal(ZoneDirection.Vertical, poster.Zones[1].Direction);
        Assert.Equal(new[] { new[] { BadgeCategory.Runtime } }, Lines(poster.Zones[1]));
    }

    [Fact]
    public void RealExport_RatingGap_IsHalved()
    {
        var poster = Migrated(LoadFixture("config-3.3.json"), ImageType.Primary);

        var rating = poster.Zones.Single(z => z.Position == BadgePosition.BottomCenter).Lines[0].Panels[0];
        Assert.Equal(BadgeCategory.Rating, rating.Type);
        Assert.Equal(25f, rating.GapPercent);
        Assert.Equal("#ffffff", rating.TextBgColor);
        Assert.Equal(new[] { "rating", "critic" }, rating.EnabledBadges);
    }

    [Fact]
    public void RealExport_ThumbZones_UseTheFirstPanelMargin_AndDropDisabledPanels()
    {
        var thumb = Migrated(LoadFixture("config-3.3.json"), ImageType.Thumb);

        Assert.Null(thumb.SameAs);
        Assert.Equal(8, thumb.SizeReduction);
        Assert.Equal(
            new[] { BadgePosition.TopLeft, BadgePosition.BottomLeft, BadgePosition.BottomRight },
            thumb.Zones.Select(z => z.Position));

        var topLeft = thumb.Zones[0];
        Assert.Equal(
            new[] { new[] { BadgeCategory.Resolution }, new[] { BadgeCategory.Hdr }, new[] { BadgeCategory.Codec } },
            Lines(topLeft));
        Assert.Equal(0f, topLeft.MarginXPercent);

        Assert.DoesNotContain(
            thumb.Zones.SelectMany(z => z.Lines).SelectMany(l => l.Panels),
            p => p.Type is BadgeCategory.Audio or BadgeCategory.Language or BadgeCategory.Subtitle);
        Assert.Equal(ZoneDirection.Vertical, thumb.Zones[2].Direction);
    }

    [Fact]
    public void RealExport_AudioHighest_KeepsTheDefaultTrack_OtherPanelsUnchanged()
    {
        var poster = Migrated(LoadFixture("config-3.3.json"), ImageType.Primary);
        var panels = poster.Zones.SelectMany(z => z.Lines).SelectMany(l => l.Panels).ToDictionary(p => p.Type);

        Assert.Equal(BadgeDisplayMode.DefaultTrack, panels[BadgeCategory.Audio].ShowMode);
        Assert.Equal(BadgeDisplayMode.Highest, panels[BadgeCategory.Resolution].ShowMode);
        Assert.Equal(BadgeDisplayMode.Highest, panels[BadgeCategory.Hdr].ShowMode);
        Assert.Equal(BadgeDisplayMode.Highest, panels[BadgeCategory.Codec].ShowMode);
        Assert.Equal(BadgeDisplayMode.All, panels[BadgeCategory.Rating].ShowMode);
    }

    [Fact]
    public void AudioAll_StaysAll()
    {
        var config = new PluginConfiguration();
        config.PosterConfig.AudioPanel.ShowMode = BadgeDisplayMode.All;

        var audio = Migrated(config, ImageType.Primary).Zones
            .SelectMany(z => z.Lines).SelectMany(l => l.Panels).Single(p => p.Type == BadgeCategory.Audio);

        Assert.Equal(BadgeDisplayMode.All, audio.ShowMode);
    }

    [Fact]
    public void Defaults_KeepAudioHighest()
    {
        var (profiles, _) = ConfigMigration.FromV3(new PluginConfiguration(), userSettings: false);

        var audio = profiles.Single().Images.SelectMany(i => i.Zones).SelectMany(z => z.Lines)
            .SelectMany(l => l.Panels).Where(p => p.Type == BadgeCategory.Audio);
        Assert.All(audio, p => Assert.Equal(BadgeDisplayMode.Highest, p.ShowMode));
    }

    [Fact]
    public void RealExport_OnlyADefaultProfile_AndTheFourImageTypes()
    {
        var (profiles, assignments) = ConfigMigration.FromV3(LoadFixture("config-3.3.json"), userSettings: true);

        var profile = Assert.Single(profiles);
        Assert.Equal(BadgeProfile.DefaultProfileId, profile.Id);
        Assert.True(profile.ShowOnEpisodes);
        Assert.Equal(
            new[] { ImageType.Primary, ImageType.Thumb, ImageType.Backdrop, ImageType.Logo },
            profile.Images.Select(i => i.ImageType));
        Assert.False(profile.Images[2].Enabled);
        Assert.False(profile.Images[3].Enabled);
        Assert.Empty(assignments);
    }

    [Fact]
    public void ExcludedLibraries_BecomeNoProfileAssignments()
    {
        var config = new PluginConfiguration { ExcludedLibraryIds = new List<string> { "aaa", "bbb" } };

        var (_, assignments) = ConfigMigration.FromV3(config, userSettings: true);

        Assert.Equal(new[] { "aaa", "bbb" }, assignments.Select(a => a.LibraryId));
        Assert.All(assignments, a => Assert.Null(a.ProfileId));
    }

    [Fact]
    public void ThumbnailSameAsPoster_BecomesSameAs_WithThePosterSwitch()
    {
        var config = new PluginConfiguration { ThumbnailSameAsPoster = true, ThumbnailSizeReduction = 5 };
        config.PosterConfig.Enabled = false;

        var thumb = Migrated(config, ImageType.Thumb);

        Assert.Equal(ImageType.Primary, thumb.SameAs);
        Assert.Equal(5, thumb.SizeReduction);
        Assert.False(thumb.Enabled);
        Assert.NotEmpty(thumb.Zones);
    }

    [Fact]
    public void InlineWithPrevious_JoinsAHorizontalLine_Only()
    {
        var config = new PluginConfiguration();
        var poster = config.PosterConfig;
        foreach (var panel in new[] { poster.ResolutionPanel, poster.HdrPanel, poster.CodecPanel, poster.AudioPanel })
        {
            panel.Position = BadgePosition.BottomLeft;
            panel.Layout = BadgeLayout.Horizontal;
        }

        poster.HdrPanel.InlineWithPrevious = true;
        poster.CodecPanel.Layout = BadgeLayout.Vertical;
        poster.AudioPanel.InlineWithPrevious = true;
        poster.LanguagePanel.Enabled = false;
        poster.SubtitlePanel!.Enabled = false;

        var zone = Migrated(config, ImageType.Primary).Zones.Single();

        Assert.Equal(ZoneDirection.Horizontal, zone.Direction);
        Assert.Equal(
            new[]
            {
                new[] { BadgeCategory.Resolution, BadgeCategory.Hdr },
                new[] { BadgeCategory.Codec },
                new[] { BadgeCategory.Audio }
            },
            Lines(zone));
    }

    [Fact]
    public void FreshInstallDefaults_GiveOneTopLeftColumn()
    {
        var poster = Migrated(new PluginConfiguration(), ImageType.Primary);

        var zone = Assert.Single(poster.Zones);
        Assert.Equal(BadgePosition.TopLeft, zone.Position);
        Assert.Equal(ZoneDirection.Vertical, zone.Direction);
        Assert.Equal(
            new[] { BadgeCategory.Resolution, BadgeCategory.Hdr, BadgeCategory.Codec, BadgeCategory.Audio, BadgeCategory.Language, BadgeCategory.Subtitle },
            Lines(zone).Single());
    }

    private static BadgeTypeStyleOverride Override(string key, string color) =>
        new() { BadgeKey = key, BgColor = color, TextColor = "#FFFFFF", BgOpacity = 128, CornerRadius = 10 };

    private static List<BadgeTypeStyleOverride> ConvertedOverrides(params BadgeTypeStyleOverride[] overrides) =>
        ConfigMigration.ToPanel(BadgeCategory.Audio, new BadgePanelSettings { BadgeTypeOverrides = overrides.ToList() }).BadgeTypeOverrides;

    [Fact]
    public void ChannelColors_BecomeColorsOfEachChannelLayout()
    {
        var overrides = ConvertedOverrides(Override("atmos", "#0000FF"), Override("channel", "#FF0000"));

        Assert.Equal(new[] { "atmos", "7.1", "5.1", "stereo" }, overrides.Select(o => o.BadgeKey));
        Assert.All(overrides.Skip(1), o =>
        {
            Assert.Equal("#FF0000", o.BgColor);
            Assert.Equal("#FFFFFF", o.TextColor);
            Assert.Equal(128, o.BgOpacity);
            Assert.Equal(10, o.CornerRadius);
        });
    }

    [Fact]
    public void ChannelColors_KeepALayoutsOwnColors()
    {
        var overrides = ConvertedOverrides(Override("channel", "#FF0000"), Override("5.1", "#00FF00"));

        Assert.Equal("#00FF00", overrides.Single(o => o.BadgeKey == "5.1").BgColor);
        Assert.Equal("#FF0000", overrides.Single(o => o.BadgeKey == "7.1").BgColor);
        Assert.Equal("#FF0000", overrides.Single(o => o.BadgeKey == "stereo").BgColor);
        Assert.Equal(3, overrides.Count);
    }
}
