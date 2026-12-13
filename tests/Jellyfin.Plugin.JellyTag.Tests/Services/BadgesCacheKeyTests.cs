using Jellyfin.Plugin.JellyTag.Configuration;
using Jellyfin.Plugin.JellyTag.Services;

namespace Jellyfin.Plugin.JellyTag.Tests.Services;

public class BadgesCacheKeyTests
{
    [Fact]
    public void RenamedLibrary_GivesANewKey()
    {
        var before = LibraryBadges.For([("aaaa", "Films")], new PluginConfiguration());
        var after = LibraryBadges.For([("aaaa", "Movies")], new PluginConfiguration());

        Assert.NotEqual(ImageCacheService.BadgesCacheKey(before), ImageCacheService.BadgesCacheKey(after));
    }

    [Fact]
    public void SameBadges_GiveTheSameKey()
    {
        var first = LibraryBadges.For([("aaaa", "Films")], new PluginConfiguration());
        var second = LibraryBadges.For([("aaaa", "Films")], new PluginConfiguration());

        Assert.Equal(ImageCacheService.BadgesCacheKey(first), ImageCacheService.BadgesCacheKey(second));
    }
}
