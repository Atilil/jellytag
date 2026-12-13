using Jellyfin.Plugin.JellyTag.Configuration;

namespace Jellyfin.Plugin.JellyTag.Tests.Configuration;

// The badge options the config page offers, as GET JellyTag/Catalogue serves them.
public class BadgeOptionListTests
{
    // "Channel layout" is one badge option that saves the three layouts.
    [Fact]
    public void Audio_OffersChannelLayout_AsOneOption()
    {
        var options = BadgeCatalogue.Options(BadgeCategory.Audio);

        Assert.Equal(
            ["Dolby Atmos", "DTS:X", "Dolby TrueHD", "DTS-HD MA", "Channel layout (7.1/5.1/Stereo)"],
            options.Select(o => o.Label));
        var channel = options[^1];
        Assert.Equal(["7.1", "5.1", "stereo"], channel.SavedKeys);
        Assert.Equal(["7.1", "5.1", "Stereo"], channel.Badges.Select(b => b.Label));
        Assert.Equal(["7.1", "5.1", "STEREO"], channel.Badges.Select(b => b.Text));
    }

    // One option saved as "dvprofile" covers a badge per profile, with no custom text.
    [Fact]
    public void Hdr_OffersDolbyVisionProfile_AsOneOption()
    {
        var dv = BadgeCatalogue.Options(BadgeCategory.Hdr).Single(o => o.SavedKeys.SequenceEqual(["dvprofile"]));

        Assert.Equal("Dolby Vision profile (DV P8.1...)", dv.Label);
        Assert.Equal(["dvp5", "dvp7", "dvp8.1", "dvp8.2", "dvp8.4", "dvp10.0", "dvp10.1", "dvp10.2", "dvp10.4"], dv.Badges.Select(b => b.Key));
        Assert.Equal("DV P8.1", dv.Badges[2].Label);
        Assert.All(dv.Badges, b => Assert.True(b.HasImage));
        Assert.All(dv.Badges, b => Assert.False(b.HasCustomText));
        Assert.All(dv.Badges, b => Assert.True(b.HasOwnColors));
    }

    // Image badges take a custom image and a custom text; rating icons only an image; video length neither.
    [Theory]
    [InlineData(BadgeCategory.Resolution, "4k", "4K / UHD", "4K", true, true)]
    [InlineData(BadgeCategory.Hdr, "hdr", "Other HDR (unknown type)", "Other HDR", true, true)]
    [InlineData(BadgeCategory.Codec, "h264", "H.264 / AVC", "H.264", true, true)]
    [InlineData(BadgeCategory.Rating, "rating", "TMDB / IMDb rating", "Rating", true, false)]
    [InlineData(BadgeCategory.Rating, "critic", "Rotten Tomatoes critics", "Critics", true, false)]
    [InlineData(BadgeCategory.Runtime, "runtime", "Video length", "Video length", false, false)]
    public void Badge_HasItsLabels_AndCustomizations(
        BadgeCategory category, string key, string optionLabel, string label, bool image, bool customText)
    {
        var option = BadgeCatalogue.Options(category).Single(o => o.Badges.Any(b => b.Key == key));
        var badge = option.Badges.Single();

        Assert.Equal(optionLabel, option.Label);
        Assert.Equal(label, badge.Label);
        Assert.Equal(image, badge.HasImage);
        Assert.Equal(image, badge.HasOwnColors);
        Assert.Equal(customText, badge.HasCustomText);
    }

    // Every fixed badge is offered once, under the option it is saved as.
    [Fact]
    public void EveryEntry_IsInExactlyOneOption()
    {
        var offered = Enum.GetValues<BadgeCategory>()
            .SelectMany(BadgeCatalogue.Options)
            .SelectMany(o => o.Badges.Select(b => (b.Key, o.SavedKeys)))
            .ToList();

        Assert.Equal(BadgeCatalogue.Entries.Select(e => e.Key).Order(), offered.Select(o => o.Key).Order());
        Assert.All(offered, o => Assert.Contains(BadgeCatalogue.Find(o.Key)!.Option, o.SavedKeys));
    }

    // Options are grouped by label: two options given the same label by mistake would merge into one.
    [Fact]
    public void OnlyChannelLayout_SavesSeveralKeys()
    {
        var merged = Enum.GetValues<BadgeCategory>()
            .SelectMany(BadgeCatalogue.Options)
            .Where(o => o.SavedKeys.Count > 1)
            .Select(o => o.Label);

        Assert.Equal(["Channel layout (7.1/5.1/Stereo)"], merged);
    }
}
