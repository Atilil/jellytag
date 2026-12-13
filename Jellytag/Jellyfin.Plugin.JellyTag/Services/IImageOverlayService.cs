using Jellyfin.Plugin.JellyTag.Configuration;

namespace Jellyfin.Plugin.JellyTag.Services;

/// <summary>
/// Interface for image overlay service.
/// </summary>
public interface IImageOverlayService
{
    /// <summary>
    /// Adds multiple badge overlays to an image using per-panel configuration.
    /// Returns the result stream, its content type, and whether any badge was drawn: when none is,
    /// the stream holds the original image in its own format.
    /// </summary>
    Task<(Stream Stream, string ContentType, bool HasBadges)> AddBadgeOverlaysAsync(Stream originalImage, List<BadgeInfo> badges, ProfileImageConfig imageConfig);

    /// <summary>
    /// Determines if a badge should be shown based on the panels placed in the image type.
    /// </summary>
    bool ShouldShowBadge(BadgeInfo badge, ProfileImageConfig imageConfig);

    /// <summary>
    /// Reloads all badge images from resources and custom badges directory.
    /// </summary>
    void ReloadBadges();
}
