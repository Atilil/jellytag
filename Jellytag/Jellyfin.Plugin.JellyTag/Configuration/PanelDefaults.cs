using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.JellyTag.Configuration;

/// <summary>
/// Settings a panel and a zone start with when they are added on the configuration page.
/// </summary>
public class PanelDefaults
{
    public BadgeZone Zone { get; set; } = new();
    public Dictionary<BadgeCategory, BadgePanel> Panels { get; set; } = new();

    /// <summary>
    /// The defaults of a fresh installation, converted like any 3.x configuration so that they have a
    /// single source. Panels that are off by default (video length, ratings) are taken too.
    /// </summary>
    public static PanelDefaults For(ImageType imageType)
    {
        var fresh = new PluginConfiguration();
        fresh.EnsureSubtitlePanels();

        // A backdrop is wide like a thumb. A logo has no 3.x settings: it takes the poster ones.
        var wide = imageType is ImageType.Thumb or ImageType.Backdrop;
        var old = wide ? fresh.ThumbnailConfig : fresh.PosterConfig;
        var panels = new Dictionary<BadgeCategory, BadgePanel>
        {
            [BadgeCategory.Resolution] = ConfigMigration.ToPanel(BadgeCategory.Resolution, old.ResolutionPanel),
            [BadgeCategory.Hdr] = ConfigMigration.ToPanel(BadgeCategory.Hdr, old.HdrPanel),
            [BadgeCategory.Codec] = ConfigMigration.ToPanel(BadgeCategory.Codec, old.CodecPanel),
            [BadgeCategory.Audio] = ConfigMigration.ToPanel(BadgeCategory.Audio, old.AudioPanel),
            [BadgeCategory.Language] = ConfigMigration.ToPanel(BadgeCategory.Language, old.LanguagePanel),
            [BadgeCategory.Subtitle] = ConfigMigration.ToPanel(BadgeCategory.Subtitle, old.SubtitlePanel!),
            [BadgeCategory.Runtime] = ConfigMigration.ToPanel(BadgeCategory.Runtime, old.RuntimePanel),
            [BadgeCategory.Rating] = ConfigMigration.ToPanel(BadgeCategory.Rating, old.RatingPanel),

            // New in 4.0: a library name is text, the size of the other badges of this image type.
            [BadgeCategory.Library] = new BadgePanel
            {
                Type = BadgeCategory.Library,
                Style = BadgeStyle.Text,
                SizePercent = old.ResolutionPanel.SizePercent
            }
        };

        // The zone that holds the resolution panel in a fresh installation, without its panels.
        var zone = ConfigMigration.FromV3(fresh, userSettings: false).Profiles[0].Images
            .First(i => i.ImageType == (wide ? ImageType.Thumb : ImageType.Primary))
            .Zones[0];
        zone.Lines.Clear();

        return new PanelDefaults { Zone = zone, Panels = panels };
    }
}
