using Jellyfin.Plugin.JellyTag.Configuration;
using Jellyfin.Plugin.JellyTag.Services;

namespace Jellyfin.Plugin.JellyTag.Tests.Services;

public class BadgesCacheKeyTests
{
    [Fact]
    public void NewText_GivesANewKey()
    {
        BadgeInfo[] before = [new() { Category = BadgeCategory.Rating, BadgeKey = "rating", DisplayText = "7.8" }];
        BadgeInfo[] after = [new() { Category = BadgeCategory.Rating, BadgeKey = "rating", DisplayText = "8.1" }];

        Assert.NotEqual(ImageCacheService.BadgesCacheKey(before), ImageCacheService.BadgesCacheKey(after));
    }

    [Fact]
    public void SameBadges_GiveTheSameKey()
    {
        var first = LibraryBadges.For([("aaaa", "Films")], [], []);
        var second = LibraryBadges.For([("aaaa", "Films")], [], []);

        Assert.Equal(ImageCacheService.BadgesCacheKey(first), ImageCacheService.BadgesCacheKey(second));
    }
}
