using Jellyfin.Plugin.JellyTag.Configuration;
using Jellyfin.Plugin.JellyTag.Services;

namespace Jellyfin.Plugin.JellyTag.Tests.Configuration;

public class ParentalRatingTests
{
    [Theory]
    [InlineData("G")]
    [InlineData("PG")]
    [InlineData("PG-13")]
    [InlineData("R")]
    [InlineData("NC-17")]
    [InlineData("TV-PG")]
    [InlineData("TV-14")]
    [InlineData("TV-MA")]
    public void SupportedRating_CreatesBadge(string rating)
    {
        var facts = new ItemFacts(
            null, [],
            OfficialRating: rating);

        var badges = QualityDetectionService.Detect(facts);

        Assert.Contains(badges, b =>
            b.Category == BadgeCategory.ParentalRating &&
            b.DisplayText == rating);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("UNKNOWN")]
    [InlineData("NOT-A-RATING")]
    public void MissingOrUnsupportedRating_DoesNotCreateBadge(
        string? rating)
    {
        var facts = new ItemFacts(
            null, [],
            OfficialRating: rating);

        var badges = QualityDetectionService.Detect(facts);

        Assert.DoesNotContain(badges, b =>
            b.Category == BadgeCategory.ParentalRating);
    }
}
