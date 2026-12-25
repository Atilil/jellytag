using Jellyfin.Plugin.JellyTag.Services;

namespace Jellyfin.Plugin.JellyTag.Configuration;

/// <summary>
/// How a fixed badge is drawn without a custom badge.
/// </summary>
internal enum BadgeArt
{
    /// <summary>Its image; as text in a panel with the text style.</summary>
    Image,

    /// <summary>Its text, after its image as an icon.</summary>
    Icon,

    /// <summary>Its text only.</summary>
    TextOnly
}

/// <summary>
/// A badge whose key is known before any item is read, unlike languages, subtitles and libraries.
/// </summary>
/// <param name="Category">Its category.</param>
/// <param name="Key">Its badge key.</param>
/// <param name="Option">The badge option that shows it, as saved in a panel's EnabledBadges.</param>
/// <param name="Rank">Its place within its category, best first: the "Highest" mode keeps the lowest.</param>
/// <param name="Text">Its default text; null when the text is computed per item (rating, video length).</param>
/// <param name="Art">How it is drawn.</param>
/// <param name="OnByDefault">Whether its option is ticked in a fresh installation.</param>
/// <param name="Label">Its name in the custom badge gallery and the color overrides.</param>
/// <param name="OptionLabel">The label of its badge option on the config page; badges with the same one share the option.</param>
internal sealed record FixedBadge(
    BadgeCategory Category, string Key, string Option, int Rank, string? Text, BadgeArt Art, bool OnByDefault,
    string Label, string OptionLabel)
{
    /// <summary>
    /// Whether a custom badge can replace its image.
    /// </summary>
    public bool HasImage => Art != BadgeArt.TextOnly;

    /// <summary>
    /// Whether a color override can give it colors of its own in a text panel. A text computed per item
    /// (video length) only has the panel's colors.
    /// </summary>
    public bool HasOwnColors => Art != BadgeArt.TextOnly;

    /// <summary>
    /// Whether a custom badge can replace its default text. A Dolby Vision profile keeps "DV P" + profile.
    /// </summary>
    public bool HasCustomText => Art == BadgeArt.Image && Option != BadgeCatalogue.DvProfileOption;

    /// <summary>
    /// Its embedded image, named like its custom badge; empty for a text-only badge.
    /// </summary>
    internal string FileName => Art == BadgeArt.TextOnly ? string.Empty : BadgeCatalogue.FileStem(Key) + ".svg";

    /// <summary>
    /// A detected badge of this kind.
    /// </summary>
    /// <param name="displayText">Its text when computed per item.</param>
    internal BadgeInfo ToBadge(string? displayText = null) => new()
    {
        Category = Category,
        BadgeKey = Key,
        ResourceFileName = Art == BadgeArt.Image ? FileName : string.Empty,
        IconFileName = Art == BadgeArt.Icon ? FileName : string.Empty,
        DisplayText = displayText
    };
}

/// <summary>
/// A badge option of a panel, as the config page offers it.
/// </summary>
/// <param name="Label">Its label.</param>
/// <param name="SavedKeys">What ticking it saves in the panel's EnabledBadges.</param>
/// <param name="Badges">The badges it shows.</param>
internal sealed record BadgeOption(string Label, IReadOnlyList<string> SavedKeys, IReadOnlyList<FixedBadge> Badges);

/// <summary>
/// Every fixed badge, described once: detection, drawing, the defaults and the custom badge endpoints
/// read it, and the config page builds its badge options and custom badges from it. Adding a fixed badge
/// means one entry here and its detection rule.
/// </summary>
internal static class BadgeCatalogue
{
    /// <summary>
    /// The audio channel layouts, best first. The config page shows them as one "Channel layout" option,
    /// but saves each of them.
    /// </summary>
    internal static readonly string[] ChannelLayouts = ["7.1", "5.1", "stereo"];

    /// <summary>
    /// The badge option that shows every Dolby Vision profile badge. Each profile has its own
    /// badge key, so that its colors can be overridden.
    /// </summary>
    internal const string DvProfileOption = "dvprofile";

    /// <summary>
    /// Dolby Vision profiles as "5", "7" or "8.1". Profiles 8 and 10 come in variants named after
    /// the base layer compatibility ID (1 = HDR10, 2 = SDR, 4 = HLG).
    /// FEL and MEL (profile 7) are not exposed by Jellyfin.
    /// </summary>
    internal static readonly string[] KnownDvProfiles = ["5", "7", "8.1", "8.2", "8.4", "10.0", "10.1", "10.2", "10.4"];

    private const string ChannelLayoutLabel = "Channel layout (7.1/5.1/Stereo)";
    private const string DvProfilePrefix = "dvp";
    private const int DvProfileRank = 1;

    /// <summary>
    /// Every entry, in the order of the config page within a category.
    /// </summary>
    internal static readonly IReadOnlyList<FixedBadge> Entries =
    [
        Image(BadgeCategory.Resolution, "4k", 0, "4K", "4K", "4K / UHD"),
        Image(BadgeCategory.Resolution, "1080p", 1, "1080p", "1080p"),
        Image(BadgeCategory.Resolution, "720p", 2, "720p", "720p"),
        Image(BadgeCategory.Resolution, "sd", 3, "SD", "SD"),

        Image(BadgeCategory.Hdr, "hdr10", 4, "HDR10", "HDR10"),
        Image(BadgeCategory.Hdr, "hdr10plus", 2, "HDR10+", "HDR10+"),
        Image(BadgeCategory.Hdr, "dv", 0, "DV", "Dolby Vision"),
        Image(BadgeCategory.Hdr, "hlg", 3, "HLG", "HLG"),
        Image(BadgeCategory.Hdr, "hdr", 5, "HDR", "Other HDR", "Other HDR (unknown type)", onByDefault: false),
        Image(BadgeCategory.Hdr, "3d", 10, "3D", "3D"),
        .. KnownDvProfiles.Select(DvProfileEntry),

        Image(BadgeCategory.Codec, "h264", 0, "H.264", "H.264", "H.264 / AVC"),
        Image(BadgeCategory.Codec, "hevc", 0, "HEVC", "HEVC", "HEVC / H.265"),
        Image(BadgeCategory.Codec, "av1", 0, "AV1", "AV1"),
        Image(BadgeCategory.Codec, "vp9", 0, "VP9", "VP9"),

        Image(BadgeCategory.Audio, "atmos", 0, "ATMOS", "Atmos", "Dolby Atmos"),
        Image(BadgeCategory.Audio, "dtsx", 2, "DTS:X", "DTS:X"),
        Image(BadgeCategory.Audio, "truehd", 1, "TrueHD", "TrueHD", "Dolby TrueHD"),
        Image(BadgeCategory.Audio, "dtshdma", 3, "DTS-HD MA", "DTS-HD MA"),
        Image(BadgeCategory.Audio, ChannelLayouts[0], 4, "7.1", "7.1", ChannelLayoutLabel),
        Image(BadgeCategory.Audio, ChannelLayouts[1], 5, "5.1", "5.1", ChannelLayoutLabel),
        Image(BadgeCategory.Audio, ChannelLayouts[2], 6, "STEREO", "Stereo", ChannelLayoutLabel),

        new(BadgeCategory.Runtime, "runtime", "runtime", 0, null, BadgeArt.TextOnly, OnByDefault: true, "Video length", "Video length"),

        .. new[] { "G", "PG", "PG-13", "R", "NC-17", "NR", "UNRATED", "TV-Y", "TV-Y7", "TV-G", "TV-PG", "TV-14", "TV-MA" }.Select((r, i) => new FixedBadge(BadgeCategory.ParentalRating, r.ToLowerInvariant(), r.ToLowerInvariant(), i, r, BadgeArt.TextOnly, true, r, r)),
        new(BadgeCategory.Rating, "rating", "rating", 0, null, BadgeArt.Icon, OnByDefault: true, "Rating", "TMDB / IMDb rating"),
        new(BadgeCategory.Rating, "critic", "critic", 0, null, BadgeArt.Icon, OnByDefault: true, "Critics", "Rotten Tomatoes critics"),
    ];

    private static readonly Dictionary<string, FixedBadge> ByKey =
        Entries.ToDictionary(e => e.Key, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The entry of a badge key, or null for a badge computed per item. A Dolby Vision profile the
    /// catalogue does not list gets an entry too, drawn as text unless a custom badge replaces it.
    /// </summary>
    internal static FixedBadge? Find(string badgeKey) =>
        ByKey.TryGetValue(badgeKey, out var entry) ? entry
        : IsDvProfile(badgeKey) ? DvProfileEntry(badgeKey[DvProfilePrefix.Length..])
        : null;

    /// <summary>
    /// The entry of a badge key in a category, or null.
    /// </summary>
    internal static FixedBadge? Find(BadgeCategory category, string badgeKey) =>
        Find(badgeKey) is { } entry && entry.Category == category ? entry : null;

    /// <summary>
    /// A detected badge of a fixed badge key.
    /// </summary>
    /// <param name="displayText">Its text when computed per item.</param>
    /// <exception cref="InvalidOperationException">The key is not in the catalogue.</exception>
    internal static BadgeInfo Badge(BadgeCategory category, string badgeKey, string? displayText = null) =>
        (Find(category, badgeKey) ?? throw new InvalidOperationException($"No fixed badge {category}/{badgeKey}"))
            .ToBadge(displayText);

    /// <summary>
    /// The badge options ticked in a fresh installation, in the order of the config page.
    /// </summary>
    internal static List<string> DefaultOptions(BadgeCategory category) =>
        Entries.Where(e => e.Category == category && e.OnByDefault).Select(e => e.Option).Distinct().ToList();

    /// <summary>
    /// The badge options of a category's panel, in the order of the config page.
    /// </summary>
    internal static IReadOnlyList<BadgeOption> Options(BadgeCategory category) =>
        Entries.Where(e => e.Category == category)
            .GroupBy(e => e.OptionLabel)
            .Select(g => new BadgeOption(g.Key, g.Select(e => e.Option).Distinct().ToList(), g.ToList()))
            .ToList();

    /// <summary>
    /// The badge options of every category of fixed badges.
    /// </summary>
    internal static Dictionary<BadgeCategory, IReadOnlyList<BadgeOption>> OptionsByCategory() =>
        Entries.Select(e => e.Category).Distinct().ToDictionary(c => c, Options);

    /// <summary>
    /// "8.1" -> "dvp8.1", the key the config page stores the profile's colors under.
    /// </summary>
    internal static string DvProfileKey(string profile) => DvProfilePrefix + profile;

    /// <summary>
    /// Any "dvp" key counts, profiles the catalogue does not list included: the option shows them too.
    /// </summary>
    internal static bool IsDvProfile(string badgeKey) =>
        badgeKey.StartsWith(DvProfilePrefix, StringComparison.OrdinalIgnoreCase)
        && !string.Equals(badgeKey, DvProfileOption, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The badge option saved in a panel's EnabledBadges that covers the badge key.
    /// </summary>
    internal static string OptionOf(string badgeKey) => Find(badgeKey)?.Option ?? badgeKey;

    /// <summary>
    /// File name without extension of a badge, embedded or custom: flags keep their key ("flag-eng"),
    /// other badges get a prefix ("5.1" -> "badge-5_1").
    /// </summary>
    internal static string FileStem(string badgeKey) =>
        badgeKey.StartsWith("flag-", StringComparison.OrdinalIgnoreCase)
            ? badgeKey.ToLowerInvariant()
            : "badge-" + badgeKey.Replace('.', '_');

    private static FixedBadge Image(
        BadgeCategory category, string key, int rank, string text, string label, string? optionLabel = null, bool onByDefault = true) =>
        new(category, key, key, rank, text, BadgeArt.Image, onByDefault, label, optionLabel ?? label);

    private static FixedBadge DvProfileEntry(string profile)
    {
        var text = "DV P" + profile;
        return new(BadgeCategory.Hdr, DvProfileKey(profile), DvProfileOption, DvProfileRank, text, BadgeArt.Image, OnByDefault: false,
            text, "Dolby Vision profile (DV P8.1...)");
    }
}
