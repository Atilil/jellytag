using Jellyfin.Plugin.JellyTag.Configuration;
using Jellyfin.Plugin.JellyTag.Services;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.JellyTag.Tests.Services;

// Detection from the facts collected about an item, without Jellyfin.
public class DetectFromFactsTests
{
    private static MediaStream Video(int width, int height, string codec, bool hdr10 = false) => new()
    {
        Type = MediaStreamType.Video, Width = width, Height = height, Codec = codec,
        ColorTransfer = hdr10 ? "smpte2084" : null, ColorSpace = hdr10 ? "bt2020nc" : null, ColorPrimaries = hdr10 ? "bt2020" : null
    };

    private static MediaStream Audio(string codec, int channels, string language, bool isDefault = false, string profile = "") => new()
    {
        Type = MediaStreamType.Audio, Codec = codec, Channels = channels, Language = language, IsDefault = isDefault, Profile = profile
    };

    private static MediaStream Subtitle(string language) => new() { Type = MediaStreamType.Subtitle, Language = language };

    private static MediaSourceInfo Version(params MediaStream[] streams) => new() { MediaStreams = streams.ToList() };

    // The badges of one category, in the order a panel receives them.
    private static string Keys(List<BadgeInfo> badges, BadgeCategory category) =>
        string.Join(",", badges.Where(b => b.Category == category).Select(b => b.DisplayText is null ? b.BadgeKey : $"{b.BadgeKey}={b.DisplayText}"));

    [Fact]
    public void Movie_GetsTheBadgesOfItsStreamsLengthAndRatings()
    {
        var movie = new VideoFacts(
            [Version(
                Video(3840, 2160, "hevc", hdr10: true),
                Audio("truehd", 8, "fre", isDefault: true, profile: "Dolby TrueHD + Dolby Atmos"),
                Audio("aac", 2, "eng"),
                Subtitle("eng"))],
            RunTimeTicks: TimeSpan.FromMinutes(112).Ticks);

        var badges = QualityDetectionService.Detect(new ItemFacts(movie, [], CommunityRating: 7.8f));

        Assert.Equal("4k", Keys(badges, BadgeCategory.Resolution));
        Assert.Equal("hdr10", Keys(badges, BadgeCategory.Hdr));
        Assert.Equal("hevc", Keys(badges, BadgeCategory.Codec));
        Assert.Equal("atmos,truehd,7.1", Keys(badges, BadgeCategory.Audio));
        Assert.Equal("fre,eng", Keys(badges, BadgeCategory.Language));
        Assert.Equal("subeng", Keys(badges, BadgeCategory.Subtitle));
        Assert.Equal("runtime=1h 52m", Keys(badges, BadgeCategory.Runtime));
        Assert.Equal("rating=7.8", Keys(badges, BadgeCategory.Rating));
    }

    // The French subtitles of the 1080p version have their audio in the 4K version only.
    [Fact]
    public void MovieWithSeveralVersions_MatchesSubtitlesAndAudioAcrossVersions()
    {
        var movie = new VideoFacts(
        [
            Version(Video(1920, 1080, "h264"), Audio("aac", 2, "eng", isDefault: true), Subtitle("fre")),
            Version(Video(3840, 2160, "hevc"), Audio("ac3", 6, "fre", isDefault: true))
        ]);

        var badges = QualityDetectionService.Detect(new ItemFacts(movie, []));

        Assert.Equal("4k,1080p", Keys(badges, BadgeCategory.Resolution));
        Assert.Equal("h264,hevc", Keys(badges, BadgeCategory.Codec));
        Assert.Equal("eng,fre", Keys(badges, BadgeCategory.Language));
        Assert.True(badges.Single(b => b.BadgeKey == "subfra").HasMatchingAudio);
        // Each layout is the default track of a version: neither is limited to the default track mode.
        var audio = badges.Where(b => b.Category == BadgeCategory.Audio).ToList();
        Assert.Equal(["5.1", "stereo"], audio.Select(b => b.BadgeKey));
        Assert.All(audio, b => Assert.True(b.OnDefaultTrack && !b.DefaultTrackOnly));
    }

    // The first episode with the best resolution gives every badge but the video length.
    [Fact]
    public void Series_GetsTheBadgesOfItsBestEpisode()
    {
        var minutes = TimeSpan.FromMinutes(45).Ticks;
        VideoFacts[] episodes =
        [
            new([Version(Video(1280, 720, "h264"), Audio("aac", 2, "eng"))], minutes),
            new([Version(Video(1920, 1080, "hevc", hdr10: true), Audio("ac3", 6, "fre"))], minutes, Is3D: true),
            new([Version(Video(1920, 1080, "av1"), Audio("aac", 2, "jpn"))], minutes)
        ];

        var badges = QualityDetectionService.Detect(new ItemFacts(null, episodes, CriticRating: 92f));

        Assert.Equal("1080p", Keys(badges, BadgeCategory.Resolution));
        Assert.Equal("hdr10,3d", Keys(badges, BadgeCategory.Hdr));
        Assert.Equal("hevc", Keys(badges, BadgeCategory.Codec));
        Assert.Equal("5.1", Keys(badges, BadgeCategory.Audio));
        Assert.Equal("fre", Keys(badges, BadgeCategory.Language));
        Assert.Equal("", Keys(badges, BadgeCategory.Runtime));
        Assert.Equal("critic=92%", Keys(badges, BadgeCategory.Rating));
    }

    // Without a known resolution, the first episode still gives its other badges.
    [Fact]
    public void Series_WithoutKnownResolution_UsesItsFirstEpisode()
    {
        VideoFacts[] episodes =
        [
            new([Version(Audio("aac", 2, "eng"))]),
            new([Version(Audio("ac3", 6, "fre"))])
        ];

        var badges = QualityDetectionService.Detect(new ItemFacts(null, episodes));

        Assert.Equal("", Keys(badges, BadgeCategory.Resolution));
        Assert.Equal("stereo", Keys(badges, BadgeCategory.Audio));
    }

    [Fact]
    public void SeriesWithoutEpisodes_GetsItsRatingsOnly()
    {
        var badges = QualityDetectionService.Detect(new ItemFacts(null, [], CommunityRating: 8f));

        Assert.Equal(["rating"], badges.Select(b => b.BadgeKey));
    }
}
