using Jellyfin.Plugin.JellyTag.Configuration;
using Jellyfin.Plugin.JellyTag.Services;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.JellyTag.Tests.Services;

public class ImageBadgesTests
{
    private static readonly BadgeInfo FourK = new() { Category = BadgeCategory.Resolution, BadgeKey = "4k" };

    private sealed class FakeDetection(params BadgeInfo[] badges) : IQualityDetectionService
    {
        public VideoQuality GetQuality(Guid itemId) => throw new NotSupportedException();
        public VideoQuality GetQualityFromItem(BaseItem item) => throw new NotSupportedException();
        public List<BadgeInfo> DetectAllBadges(BaseItem item) => badges.ToList();
        public void ClearBadgeCache() { }
    }

    // Shows a badge when its category has a panel in the image type, like the real filter.
    private sealed class FakeFilter : IImageOverlayService
    {
        public Task<(Stream Stream, string ContentType, bool HasBadges)> AddBadgeOverlaysAsync(Stream originalImage, List<BadgeInfo> badges, ProfileImageConfig imageConfig) =>
            throw new NotSupportedException();
        public bool ShouldShowBadge(BadgeInfo badge, ProfileImageConfig imageConfig) =>
            imageConfig.Zones.SelectMany(z => z.Lines).SelectMany(l => l.Panels)
                .Any(p => p.Type == (badge.Category == BadgeCategory.Resolution ? PanelType.Resolution : PanelType.Library));
        public void ReloadBadges() { }
    }

    private static ProfileImageConfig Image(ImageType type, PanelType panel, int size = 15) => new()
    {
        ImageType = type,
        Zones = [new BadgeZone { Lines = [new ZoneLine { Panels = [new BadgePanel { Type = panel, SizePercent = size }] }] }]
    };

    private static BadgeProfile Profile(params ProfileImageConfig[] images) => new() { Images = images.ToList() };

    private static ImageBadges.Drawing? Served(BaseItem item, ImageType requested, BadgeProfile profile, params (string, string)[] libraries) =>
        ImageBadges.For(item, requested, profile, libraries, [], [], new FakeDetection(FourK), new FakeFilter());

    [Fact]
    public void EpisodePrimary_IsDrawnWithTheThumbSettings()
    {
        var profile = Profile(Image(ImageType.Primary, PanelType.Resolution, 20), Image(ImageType.Thumb, PanelType.Resolution, 10));

        var drawing = Served(new Episode(), ImageType.Primary, profile)!;

        Assert.Equal(ImageType.Thumb, drawing.Settings.ImageType);
        Assert.Equal("4k", Assert.Single(drawing.Badges).BadgeKey);
    }

    [Fact]
    public void ProfileWithoutEpisodes_DrawsNothingOnAnEpisode()
    {
        var profile = Profile(Image(ImageType.Thumb, PanelType.Resolution));
        profile.ShowOnEpisodes = false;

        Assert.Null(Served(new Episode(), ImageType.Primary, profile));
        Assert.NotNull(Served(new Movie(), ImageType.Thumb, profile));
    }

    [Fact]
    public void NoVisibleBadge_DrawsNothing()
    {
        var profile = Profile(Image(ImageType.Primary, PanelType.Library));

        Assert.Null(Served(new Movie(), ImageType.Primary, profile));
    }

    // The preview sends the texts being edited; served images get the saved ones.
    [Fact]
    public void CustomTexts_NameTheDetectedBadges()
    {
        var profile = Profile(Image(ImageType.Primary, PanelType.Resolution));
        BadgeTextOverride[] texts = [new() { Key = "4k", Text = "UHD" }];

        var drawing = ImageBadges.For(new Movie(), ImageType.Primary, profile, [], [], texts, new FakeDetection(FourK), new FakeFilter())!;

        Assert.Equal("UHD", Assert.Single(drawing.Badges).DisplayText);
        Assert.Null(FourK.DisplayText);
    }

    [Fact]
    public void Collection_DrawsNothing()
    {
        var profile = Profile(Image(ImageType.Primary, PanelType.Resolution));

        Assert.Null(Served(new BoxSet(), ImageType.Primary, profile));
        Assert.NotNull(Served(new Season(), ImageType.Primary, profile));
    }

    private static (ImageType Read, ImageBadges.Drawing? Drawing) Previewed(BaseItem item, ImageType tab, BadgeProfile profile) =>
        ImageBadges.ForPreview(item, tab, profile, [], [], [], new FakeDetection(FourK), new FakeFilter());

    // An episode's still is its primary image, drawn with the thumb settings.
    [Fact]
    public void ThumbTab_PreviewsAnEpisodeOnItsPrimaryImage()
    {
        var profile = Profile(Image(ImageType.Primary, PanelType.Resolution, 20), Image(ImageType.Thumb, PanelType.Resolution, 10));

        var (read, drawing) = Previewed(new Episode(), ImageType.Thumb, profile);

        Assert.Equal(ImageType.Primary, read);
        Assert.Equal(ImageType.Thumb, drawing!.Settings.ImageType);
    }

    // The poster settings never apply to an episode: its primary image is shown without badges.
    [Fact]
    public void PosterTab_ShowsAnEpisodeWithoutBadges()
    {
        var profile = Profile(Image(ImageType.Primary, PanelType.Resolution), Image(ImageType.Thumb, PanelType.Resolution));

        var (read, drawing) = Previewed(new Episode(), ImageType.Primary, profile);

        Assert.Equal(ImageType.Primary, read);
        Assert.Null(drawing);
    }

    // The page sends the profile as edited; the server resolves Same as and the size reduction.
    [Fact]
    public void SameAsTab_PreviewsTheSourceZones_WithSmallerPanels()
    {
        var thumb = new ProfileImageConfig { ImageType = ImageType.Thumb, SameAs = ImageType.Primary, SizeReduction = 5 };
        var profile = Profile(Image(ImageType.Primary, PanelType.Resolution, 20), thumb);

        var (read, drawing) = Previewed(new Movie(), ImageType.Thumb, profile);

        Assert.Equal(ImageType.Thumb, read);
        Assert.Equal(15, drawing!.Settings.Zones[0].Lines[0].Panels[0].SizePercent);
    }
}
