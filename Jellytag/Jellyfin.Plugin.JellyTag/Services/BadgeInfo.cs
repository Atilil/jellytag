using Jellyfin.Plugin.JellyTag.Configuration;

namespace Jellyfin.Plugin.JellyTag.Services;

/// <summary>
/// Represents a detected badge to overlay on an image.
/// </summary>
public class BadgeInfo
{
    /// <summary>
    /// Gets or sets the badge category.
    /// </summary>
    public BadgeCategory Category { get; set; }

    /// <summary>
    /// Gets or sets the badge key (unique identifier, e.g. "4k", "hdr10", "atmos").
    /// </summary>
    public string BadgeKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the embedded resource file name.
    /// </summary>
    public string ResourceFileName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets literal text to render for dynamic badges. Takes precedence over key-based text.
    /// </summary>
    public string? DisplayText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a subtitle badge's language also has an audio track.
    /// </summary>
    public bool HasMatchingAudio { get; set; }

    /// <summary>
    /// Audio badge found on the default audio track, kept by the "DefaultTrack" display mode.
    /// </summary>
    public bool OnDefaultTrack { get; set; }

    /// <summary>
    /// Audio badge found only on the default track and not among the best of all tracks (its
    /// stereo next to a 5.1 track): hidden by the "Highest" and "All" display modes.
    /// </summary>
    public bool DefaultTrackOnly { get; set; }

    /// <summary>
    /// Embedded image drawn before the text of a text badge (rating badges). Empty for none.
    /// </summary>
    public string IconFileName { get; set; } = string.Empty;

    /// <summary>
    /// Copy with another text. Detected badges are cached and shared, so a badge that needs a
    /// different text for one render is copied, never changed.
    /// </summary>
    /// <param name="displayText">Text of the copy; null to use the text named by the key.</param>
    /// <returns>The copy.</returns>
    public BadgeInfo WithDisplayText(string? displayText)
    {
        var copy = (BadgeInfo)MemberwiseClone();
        copy.DisplayText = displayText;
        return copy;
    }
}
