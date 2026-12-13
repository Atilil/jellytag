using Jellyfin.Plugin.JellyTag.Configuration;
using Jellyfin.Plugin.JellyTag.Services;

namespace Jellyfin.Plugin.JellyTag.Tests.Services;

public class BadgesCacheKeyTests
{
    [Fact]
    public void RenamedLibrary_GivesANewKey()
    {
        var before = LibraryBadges.For([("aaaa", "Films")], [], []);
        var after = LibraryBadges.For([("aaaa", "Movies")], [], []);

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
