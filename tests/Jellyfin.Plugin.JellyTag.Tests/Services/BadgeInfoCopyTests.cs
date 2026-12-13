using System.Reflection;
using Jellyfin.Plugin.JellyTag.Configuration;
using Jellyfin.Plugin.JellyTag.Services;

namespace Jellyfin.Plugin.JellyTag.Tests.Services;

public class BadgeInfoCopyTests
{
    [Fact]
    public void WithDisplayText_KeepsEveryOtherProperty()
    {
        var original = new BadgeInfo
        {
            Category = BadgeCategory.Audio,
            BadgeKey = "stereo",
            ResourceFileName = "badge-stereo.svg",
            DisplayText = "old",
            HasMatchingAudio = true,
            OnDefaultTrack = true,
            DefaultTrackOnly = true,
            IconFileName = "badge-rating.svg"
        };

        var copy = original.WithDisplayText("new");
        var fresh = new BadgeInfo();

        Assert.NotSame(original, copy);
        Assert.Equal("new", copy.DisplayText);
        foreach (var property in typeof(BadgeInfo).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.Name == nameof(BadgeInfo.DisplayText)) continue;

            var value = property.GetValue(original);

            // A property left at its default would pass even if the copy dropped it.
            Assert.False(Equals(value, property.GetValue(fresh)), $"set {property.Name} in this test");
            Assert.Equal(value, property.GetValue(copy));
        }
    }

    [Fact]
    public void WithDisplayText_LeavesTheOriginalUnchanged()
    {
        var original = new BadgeInfo { BadgeKey = "5.1" };

        original.WithDisplayText("5.1 Surround");

        Assert.Null(original.DisplayText);
    }

    [Fact]
    public void DefaultTrackMode_StillFindsTheDefaultTrackAfterTheCopy()
    {
        var badges = new List<BadgeInfo>
        {
            new() { Category = BadgeCategory.Audio, BadgeKey = "5.1" },
            new() { Category = BadgeCategory.Audio, BadgeKey = "stereo", OnDefaultTrack = true, DefaultTrackOnly = true }
        }.Select(b => b.WithDisplayText(null)).ToList();

        var shown = ImageOverlayService.ApplyShowMode(BadgeDisplayMode.DefaultTrack, badges);

        Assert.Equal("stereo", Assert.Single(shown).BadgeKey);
    }
}
