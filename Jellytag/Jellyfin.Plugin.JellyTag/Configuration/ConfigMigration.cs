using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.JellyTag.Configuration;

/// <summary>
/// Converts a 3.x configuration (one set of panels per image type, placement stored in each panel)
/// to profiles and zones, and the zones of the 4.0.0 beta to their current names.
/// </summary>
public static class ConfigMigration
{
    /// <summary>
    /// Moves the zone settings a 4.0.0 beta file stores under their old names to the current ones.
    /// </summary>
    public static void RenameBetaZoneSettings(IEnumerable<BadgeProfile> profiles)
    {
        // Runs before the normalizer repairs null lists (hand-edited or imported files): skip them.
        var zones = profiles.SelectMany(p => p?.Images ?? []).SelectMany(i => i?.Zones ?? []).OfType<BadgeZone>();
        foreach (var zone in zones)
        {
            if (zone.Arrangement is { } arrangement)
            {
                zone.Direction = arrangement == LegacyZoneArrangement.Rows ? ZoneDirection.Horizontal : ZoneDirection.Vertical;
            }

            if (zone.GroupGapPercent is { } gap)
            {
                zone.PanelGapPercent = gap;
            }

            zone.Arrangement = null;
            zone.GroupGapPercent = null;
        }
    }

    /// <summary>
    /// Builds the profiles and library assignments of a 3.x configuration. Run
    /// <see cref="PluginConfiguration.MigrateFromLegacy"/> and <see cref="PluginConfiguration.EnsureSubtitlePanels"/>
    /// first: this method reads only the 3.x panels.
    /// </summary>
    /// <param name="config">The 3.x settings.</param>
    /// <param name="userSettings">False for the defaults of a fresh installation or a reset: those take
    /// the 4.0 meaning of a setting, where a user's 3.x settings keep their 3.x result.</param>
    public static (List<BadgeProfile> Profiles, List<LibraryAssignment> Assignments) FromV3(PluginConfiguration config, bool userSettings)
    {
        var primary = ToImage(ImageType.Primary, config.PosterConfig);
        var thumb = ToImage(ImageType.Thumb, config.ThumbnailConfig);
        thumb.SizeReduction = config.ThumbnailSizeReduction;
        if (config.ThumbnailSameAsPoster)
        {
            // 3.x drew thumbs from the poster settings, including the poster's Enabled switch.
            // The thumb zones are kept so that unchecking "same as poster" restores them.
            thumb.SameAs = ImageType.Primary;
            thumb.Enabled = primary.Enabled;
        }

        var profiles = new List<BadgeProfile>
        {
            new()
            {
                Id = BadgeProfile.DefaultProfileId,
                Name = "Default",
                ShowOnEpisodes = config.ShowOnEpisodes,
                Images = new List<ProfileImageConfig> { primary, thumb }
            }
        };
        if (userSettings)
        {
            KeepAudioOnDefaultTrack(profiles);
        }

        var assignments = config.ExcludedLibraryIds
            .Select(id => new LibraryAssignment { LibraryId = id, ProfileId = null })
            .ToList();

        ConfigNormalizer.Normalize(profiles, assignments);
        return (profiles, assignments);
    }

    // 3.x "Highest" on the audio panel took the best badge of the default track; 4.0 "Highest" takes
    // the best of all tracks (#53), and the 3.x result is called "Default track only".
    private static void KeepAudioOnDefaultTrack(List<BadgeProfile> profiles)
    {
        var audioPanels = profiles.SelectMany(p => p.Images).SelectMany(i => i.Zones).SelectMany(z => z.Lines)
            .SelectMany(l => l.Panels).Where(p => p.Type == BadgeCategory.Audio && p.ShowMode == BadgeDisplayMode.Highest);
        foreach (var panel in audioPanels)
        {
            panel.ShowMode = BadgeDisplayMode.DefaultTrack;
        }
    }

    private static ProfileImageConfig ToImage(ImageType type, ImageTypeConfig? old)
    {
        var image = new ProfileImageConfig { ImageType = type, Enabled = old?.Enabled ?? false };
        if (old == null)
        {
            return image;
        }

        var panels = OrderedEnabledPanels(old);
        foreach (var position in panels.GroupBy(p => p.Settings.Position).OrderBy(g => g.Key))
        {
            image.Zones.Add(ToZone(position.Key, position.ToList()));
        }

        return image;
    }

    /// <summary>
    /// The 3.x panels of an image type with their category, in the order of
    /// ImageOverlayService.GetOrderedPanels in 3.x: with its stable sort, the panels of a position
    /// keep the order in which they were drawn.
    /// </summary>
    internal static List<(BadgeCategory Category, BadgePanelSettings? Settings)> PanelsOf(ImageTypeConfig old) =>
    [
        (BadgeCategory.Resolution, old.ResolutionPanel),
        (BadgeCategory.Hdr, old.HdrPanel),
        (BadgeCategory.Codec, old.CodecPanel),
        (BadgeCategory.Audio, old.AudioPanel),
        (BadgeCategory.Language, old.LanguagePanel),
        (BadgeCategory.Subtitle, old.SubtitlePanel),
        (BadgeCategory.Runtime, old.RuntimePanel),
        (BadgeCategory.Rating, old.RatingPanel)
    ];

    private static List<(BadgeCategory Category, BadgePanelSettings Settings)> OrderedEnabledPanels(ImageTypeConfig old)
    {
        return PanelsOf(old)
            .Where(p => p.Settings is { Enabled: true })
            .Select(p => (p.Category, p.Settings!))
            .OrderBy(p => p.Item2.Order)
            .ToList();
    }

    private static BadgeZone ToZone(BadgePosition position, List<(BadgeCategory Category, BadgePanelSettings Settings)> panels)
    {
        var first = panels[0].Settings;
        var zone = new BadgeZone
        {
            Position = position,
            Direction = first.Layout == BadgeLayout.Horizontal ? ZoneDirection.Horizontal : ZoneDirection.Vertical,
            MarginXPercent = first.MarginPercent,
            MarginYPercent = first.MarginPercent,

            // 3.x spaced the lines of a position by the first panel's gap, in percent of the badge
            // height. A text badge is half as high as it is wide, and its width is SizePercent of
            // the image width, so this gives the same space in percent of the image width.
            PanelGapPercent = first.GapPercent * first.SizePercent / 200f
        };

        if (zone.Direction == ZoneDirection.Vertical)
        {
            // 3.x stacked the vertical panels of a position one under the other: one column.
            zone.Lines.Add(new ZoneLine { Panels = panels.Select(p => ToPanel(p.Category, p.Settings)).ToList() });
            return zone;
        }

        ZoneLine? line = null;
        BadgePanelSettings? lineStart = null;
        foreach (var (category, settings) in panels)
        {
            // Same condition as ImageOverlayService.JoinsLine in 3.x.
            var joins = settings.InlineWithPrevious && lineStart is { Layout: BadgeLayout.Horizontal };
            if (!joins)
            {
                line = new ZoneLine();
                lineStart = settings;
                zone.Lines.Add(line);
            }

            line!.Panels.Add(ToPanel(category, settings));
        }

        return zone;
    }

    internal static BadgePanel ToPanel(BadgeCategory category, BadgePanelSettings old) => new()
    {
        Type = category,
        ShowMode = old.ShowMode,
        SizePercent = old.SizePercent,

        // From percent of the badge height to percent of the badge width: exact for text badges,
        // which are half as high as they are wide.
        GapPercent = old.GapPercent / 2f,
        Style = old.Style,
        TextBgColor = old.TextBgColor,
        TextBgOpacity = old.TextBgOpacity,
        TextColor = old.TextColor,
        TextCornerRadius = old.TextCornerRadius,
        BadgeTypeOverrides = SplitChannelColors(old.BadgeTypeOverrides),
        EnabledBadges = old.EnabledBadges,
        LanguageFilter = old.LanguageFilter,
        LanguageCodes = old.LanguageCodes,
        HideUndefinedLanguage = old.HideUndefinedLanguage,
        SubtitlesWithoutAudioOnly = old.SubtitlesWithoutAudioOnly,
        SubtitleLabel = old.SubtitleLabel
    };

    // The 3.x page stored the colors of its "Channel layout" entry under "channel"; the 4.0 page
    // edits each layout under its own key and would neither show nor clear "channel".
    private static List<BadgeTypeStyleOverride> SplitChannelColors(List<BadgeTypeStyleOverride> overrides)
    {
        var channel = overrides.FirstOrDefault(o => o.BadgeKey == "channel");
        if (channel == null) return overrides;

        var result = overrides.Where(o => o != channel).ToList();
        foreach (var key in BadgeCatalogue.ChannelLayouts)
        {
            if (result.Any(o => o.BadgeKey == key)) continue;
            result.Add(new BadgeTypeStyleOverride
            {
                BadgeKey = key, BgColor = channel.BgColor, BgOpacity = channel.BgOpacity,
                TextColor = channel.TextColor, CornerRadius = channel.CornerRadius
            });
        }

        return result;
    }
}
