using Jellyfin.Plugin.JellyTag.Configuration;
using Jellyfin.Plugin.JellyTag.Services;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.JellyTag.Tests.Services;

// Merged versions: detection, ordering and the Show filter chained as the render does it.
public class ShowModeTests
{
    private static MediaSourceInfo Version(int width, int height) => new()
    {
        MediaStreams = [new MediaStream { Type = MediaStreamType.Video, Width = width, Height = height, Codec = "h264" }]
    };

    private static List<string> Resolutions(BadgeDisplayMode mode, params MediaSourceInfo[] versions)
    {
        var detected = QualityDetectionService.OrderBestFirst(QualityDetectionService.MergeVersionBadges(versions, includeResolution: true));
        var panel = detected.Where(b => b.Category == BadgeCategory.Resolution).ToList();
        return ImageOverlayService.ApplyShowMode(mode, panel).Select(b => b.BadgeKey).ToList();
    }

    // Jellyfin lists the primary version first, here the 1080p one.
    [Fact]
    public void HighestKeepsTheBestVersion()
    {
        Assert.Equal(["4k"], Resolutions(BadgeDisplayMode.Highest, Version(1920, 1080), Version(3840, 2160)));
    }

    [Fact]
    public void AllShowsEveryVersionBestFirst()
    {
        Assert.Equal(["4k", "1080p"], Resolutions(BadgeDisplayMode.All, Version(1920, 1080), Version(3840, 2160)));
    }

    [Fact]
    public void SameResolutionInTwoVersionsIsOneBadge()
    {
        Assert.Equal(["1080p"], Resolutions(BadgeDisplayMode.All, Version(1920, 1080), Version(1920, 800)));
    }

    private static MediaStream Track(string codec, int channels, bool isDefault = false, string profile = "") =>
        new() { Type = MediaStreamType.Audio, Codec = codec, Channels = channels, IsDefault = isDefault, Profile = profile };

    private static List<string> Audio(BadgeDisplayMode mode, params MediaSourceInfo[] versions)
    {
        var detected = QualityDetectionService.OrderBestFirst(QualityDetectionService.MergeVersionBadges(versions, includeResolution: false));
        var panel = detected.Where(b => b.Category == BadgeCategory.Audio).ToList();
        return ImageOverlayService.ApplyShowMode(mode, panel).Select(b => b.BadgeKey).ToList();
    }

    // #53: the stereo track is the default on purpose, the file also has a 5.1 track.
    private static MediaSourceInfo GermanRecording() => new()
    {
        MediaStreams = [Track("mp2", 2, isDefault: true), Track("mp2", 2), Track("ac3", 6)]
    };

    [Theory]
    [InlineData(BadgeDisplayMode.Highest, "5.1")]
    [InlineData(BadgeDisplayMode.All, "5.1")]
    [InlineData(BadgeDisplayMode.DefaultTrack, "stereo")]
    public void AudioLooksAtEveryTrack(BadgeDisplayMode mode, string expected)
    {
        Assert.Equal(expected.Split(','), Audio(mode, GermanRecording()));
    }

    // A commentary track next to the main one adds nothing: "All" is not every channel layout.
    [Theory]
    [InlineData(BadgeDisplayMode.Highest, "atmos")]
    [InlineData(BadgeDisplayMode.All, "atmos,truehd,7.1")]
    [InlineData(BadgeDisplayMode.DefaultTrack, "atmos")]
    public void MainTrackAsDefaultKeepsTheUsualBadges(BadgeDisplayMode mode, string expected)
    {
        var version = new MediaSourceInfo
        {
            MediaStreams = [Track("truehd", 8, isDefault: true, profile: "Dolby TrueHD + Dolby Atmos"), Track("aac", 2)]
        };
        Assert.Equal(expected.Split(','), Audio(mode, version));
    }

    // Default-only in one version, among the best tracks in the other: shown by every mode.
    [Fact]
    public void BadgeAmongTheBestOfOneVersionIsNotDefaultOnly()
    {
        var stereoOnly = new MediaSourceInfo { MediaStreams = [Track("aac", 2, isDefault: true)] };
        Assert.Equal(["5.1", "stereo"], Audio(BadgeDisplayMode.All, GermanRecording(), stereoOnly));
    }

    // The 3D badge shares the HDR panel: "Highest" must keep the HDR format.
    [Fact]
    public void ThreeDComesAfterTheHdrBadges()
    {
        BadgeInfo[] detected =
        [
            new() { Category = BadgeCategory.Hdr, BadgeKey = "3d" },
            new() { Category = BadgeCategory.Hdr, BadgeKey = "hdr" }
        ];

        Assert.Equal(["hdr", "3d"], QualityDetectionService.OrderBestFirst(detected).Select(b => b.BadgeKey));
    }
}
