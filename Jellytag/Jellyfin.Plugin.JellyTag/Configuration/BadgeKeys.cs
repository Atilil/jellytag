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

    /// <summary>
    /// The badge option that shows every Dolby Vision profile badge. Each profile has its own
    /// badge key, so that its colors can be overridden.
    /// </summary>
    internal const string DvProfileOption = "dvprofile";

    /// <summary>
    /// "8.1" -> "dvp8.1", the key the config page stores the profile's colors under.
    /// </summary>
    internal static string DvProfile(string profile) => "dvp" + profile;

    internal static bool IsDvProfile(string badgeKey) =>
        badgeKey.StartsWith("dvp", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(badgeKey, DvProfileOption, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The badge option saved in a panel's EnabledBadges that covers the badge key.
    /// </summary>
    internal static string OptionOf(string badgeKey) => IsDvProfile(badgeKey) ? DvProfileOption : badgeKey;
}
