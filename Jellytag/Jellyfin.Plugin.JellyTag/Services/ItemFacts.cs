using MediaBrowser.Model.Dto;

namespace Jellyfin.Plugin.JellyTag.Services;

/// <summary>
/// What badge detection reads about one item, collected from Jellyfin beforehand.
/// </summary>
/// <param name="Video">The movie or episode itself; null for a series or a season.</param>
/// <param name="Episodes">For a series or a season, the episodes its badges come from.</param>
/// <param name="CommunityRating">Rating out of 10, as Jellyfin stores it.</param>
/// <param name="CriticRating">Rating in percent, as Jellyfin stores it.</param>
internal sealed record ItemFacts(
    VideoFacts? Video,
    IReadOnlyList<VideoFacts> Episodes,
    float? CommunityRating = null,
    float? CriticRating = null,
    string? OfficialRating = null);

/// <summary>
/// What badge detection reads about one movie or episode.
/// </summary>
/// <param name="Versions">One media source per version of the video, primary version first.</param>
/// <param name="RunTimeTicks">The video length.</param>
/// <param name="Is3D">Whether the video is 3D.</param>
internal sealed record VideoFacts(
    IReadOnlyList<MediaSourceInfo> Versions,
    long? RunTimeTicks = null,
    bool Is3D = false);
