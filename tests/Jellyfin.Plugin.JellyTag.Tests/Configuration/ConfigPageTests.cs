using System.Text.RegularExpressions;
using Jellyfin.Plugin.JellyTag.Configuration;

namespace Jellyfin.Plugin.JellyTag.Tests.Configuration;

// The config page saves badge options, custom badges and color overrides under badge keys of its own
// lists: they must be the keys of the badge catalogue, or the server never applies them (#75).
public class ConfigPageTests
{
    private static readonly string Page = ReadPage();

    private static string ReadPage()
    {
        var assembly = typeof(BadgeCatalogue).Assembly;
        var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith("configPage.html", StringComparison.Ordinal));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd();
    }

    // The body of "var NAME = {...};" or "var NAME = [...];".
    private static string Block(string name)
    {
        var match = Regex.Match(Page, $@"var {name} = ([\[{{].*?[\]}}]);", RegexOptions.Singleline);
        Assert.True(match.Success, $"{name} not found in the config page");
        return match.Groups[1].Value;
    }

    private static Dictionary<string, string> Pairs(string name) =>
        Regex.Matches(Block(name), @"'([^']+)'\s*:\s*'([^']*)'").ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);

    private static string[] DvProfiles() =>
        Regex.Matches(Block("DV_PROFILES"), @"'([^']+)'").Select(m => m.Groups[1].Value).ToArray();

    private static IEnumerable<FixedBadge> ImageBadges() => BadgeCatalogue.Entries.Where(e => e.Art == BadgeArt.Image);

    [Fact]
    public void DvProfiles_AreTheCatalogueOnes()
    {
        Assert.Equal(BadgeCatalogue.KnownDvProfiles, DvProfiles());
    }

    // The page offers "Channel layout" as one checkbox and saves the three layouts.
    [Fact]
    public void BadgeOptions_AreTheCatalogueOptions()
    {
        var offered = Regex.Matches(Block("PANEL_DEFS"), @"key:'([^']+)'")
            .Select(m => m.Groups[1].Value)
            .SelectMany(key => key == "channel" ? BadgeCatalogue.ChannelLayouts : [key]);

        Assert.Equal(BadgeCatalogue.Entries.Select(e => e.Option).Distinct().Order(), offered.Order());
    }

    // The keys of the custom badge gallery and of the color overrides.
    [Fact]
    public void ImageBadgeKeys_AreTheCatalogueKeys()
    {
        var keys = Pairs("KEY_LABELS").Keys.Concat(DvProfiles().Select(BadgeCatalogue.DvProfileKey));

        Assert.Equal(ImageBadges().Select(e => e.Key).Order(), keys.Order());
    }

    // A Dolby Vision profile has no custom badge text on the page.
    [Fact]
    public void DefaultTexts_AreTheCatalogueTexts()
    {
        var expected = ImageBadges()
            .Where(e => e.Option != BadgeCatalogue.DvProfileOption)
            .ToDictionary(e => e.Key, e => e.Text!);

        Assert.Equal(expected.OrderBy(p => p.Key), Pairs("DEFAULT_TEXTS").OrderBy(p => p.Key));
    }
}
