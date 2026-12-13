using Jellyfin.Plugin.JellyTag.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.JellyTag.Services;

/// <summary>
/// The badges drawn on one image of an item, and the settings that draw them. Served images and the
/// preview both come from here, so the preview shows what the server serves.
/// </summary>
internal static class ImageBadges
{
    /// <summary>
    /// What to draw on an image: the settings of its image type and the badges they show.
    /// </summary>
    internal sealed record Drawing(ProfileImageConfig Settings, List<BadgeInfo> Badges);

    /// <summary>
    /// Whether any image of the item can get badges: videos carry their own media badges, series and
    /// seasons those of their best episode.
    /// </summary>
    internal static bool CanCarryBadges(BaseItem item) => item is Video or Series or Season;

    /// <summary>
    /// What to draw on an image of an item with a profile, or null when the image is served as it is.
    /// </summary>
    /// <param name="libraries">Id ("N" format) and name of each library that holds the item.</param>
    /// <param name="assignments">The assignment table, which orders the library badges.</param>
    /// <param name="customTexts">Custom badge texts: the saved ones, or the ones of a preview.</param>
    internal static Drawing? For(
        BaseItem item,
        ImageType requested,
        BadgeProfile profile,
        IReadOnlyList<(string Id, string Name)> libraries,
        List<LibraryAssignment> assignments,
        IEnumerable<BadgeTextOverride> customTexts,
        IQualityDetectionService detection,
        IImageOverlayService overlay)
    {
        if (!CanCarryBadges(item) || (item is Episode && !profile.ShowOnEpisodes))
        {
            return null;
        }

        var image = BadgeSettingsResolver.ResolveImage(
            profile, BadgeSettingsResolver.TargetImageType(requested, item is Episode));
        if (image == null)
        {
            return null;
        }

        var badges = detection.DetectAllBadges(item)
            .Select(b => WithTextIfMissing(b, customTexts))
            .Concat(LibraryBadges.For(libraries, assignments, customTexts))
            .Where(b => overlay.ShouldShowBadge(b, image))
            .ToList();
        return badges.Count == 0 ? null : new Drawing(image, badges);
    }

    /// <summary>
    /// The image an item shows on a tab of the configuration page, and what the server draws on it.
    /// An episode's primary image counts as a thumb: the thumb tab previews it, and the poster tab
    /// shows it without badges, because the poster settings never apply to an episode.
    /// </summary>
    internal static (ImageType Read, Drawing? Drawing) ForPreview(
        BaseItem item,
        ImageType tab,
        BadgeProfile profile,
        IReadOnlyList<(string Id, string Name)> libraries,
        List<LibraryAssignment> assignments,
        IEnumerable<BadgeTextOverride> customTexts,
        IQualityDetectionService detection,
        IImageOverlayService overlay)
    {
        var isEpisode = item is Episode;
        var read = tab == ImageType.Thumb && isEpisode ? ImageType.Primary : tab;
        return BadgeSettingsResolver.TargetImageType(read, isEpisode) == tab
            ? (read, For(item, read, profile, libraries, assignments, customTexts, detection, overlay))
            : (read, null);
    }

    // Badges named by their key take their text from the given list; badges with a text of their
    // own (ratings, video length) keep it.
    private static BadgeInfo WithTextIfMissing(BadgeInfo badge, IEnumerable<BadgeTextOverride> texts) =>
        !string.IsNullOrEmpty(badge.DisplayText) ? badge : badge.WithDisplayText(ImageOverlayService.BadgeText(badge.BadgeKey, texts));
}
