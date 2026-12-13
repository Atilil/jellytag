namespace Jellyfin.Plugin.JellyTag.Configuration;

/// <summary>
/// Badge keys that the settings handle as a group.
/// </summary>
internal static class BadgeKeys
{
    /// <summary>
    /// The audio channel layouts, best first. The config page shows them as one "Channel layout" entry.
    /// </summary>
    internal static readonly string[] ChannelLayouts = ["7.1", "5.1", "stereo"];
}
