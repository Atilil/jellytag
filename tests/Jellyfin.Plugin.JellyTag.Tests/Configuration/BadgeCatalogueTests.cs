using System.Globalization;
using Jellyfin.Plugin.JellyTag.Configuration;
using Jellyfin.Plugin.JellyTag.Services;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.JellyTag.Tests.Configuration;

public class BadgeCatalogueTests
{
    private static HashSet<string> EmbeddedAssets() =>
        typeof(BadgeCatalogue).Assembly.GetManifestResourceNames()
            .Where(name => name.Contains(".Assets."))
            .Select(name => name[(name.IndexOf(".Assets.", StringComparison.Ordinal) + ".Assets.".Length)..])
            .ToHashSet();

    // A badge without its embedded image would be detected but drawn as text.
    [Fact]
    public void EveryEntry_HasItsEmbeddedImage_OrIsTextOnly()
    {
        var resources = EmbeddedAssets();

        var missing = BadgeCatalogue.Entries
            .Where(e => e.Art != BadgeArt.TextOnly && !resources.Contains(e.FileName))
            .Select(e => e.Key);

        Assert.Empty(missing);
    }

    private const string Pq = "smpte2084";
    private const string Hlg = "arib-std-b67";

    // Fields as ffprobe fills them; Jellyfin derives the HDR format from them.
    private static MediaStream VideoStream(int width, string codec, string transfer, int? dvProfile = null, int? dvCompatId = null, bool hdr10Plus = false) => new()
    {
        Type = MediaStreamType.Video, Width = width, Height = width / 2, Codec = codec,
        ColorTransfer = transfer, ColorSpace = "bt2020nc", ColorPrimaries = "bt2020",
        DvProfile = dvProfile, DvBlSignalCompatibilityId = dvCompatId,
        RpuPresentFlag = dvProfile is null ? null : 1, BlPresentFlag = dvProfile is null ? null : 1,
        Hdr10PlusPresentFlag = hdr10Plus
    };

    private static MediaStream AudioStream(string codec, string profile, int channels) =>
        new() { Type = MediaStreamType.Audio, Codec = codec, Profile = profile, Channels = channels };

    // Inputs that reach every branch of the detection rules: a new rule needs its input here.
    private static IEnumerable<BadgeInfo> EveryDetectableBadge()
    {
        var videos = new List<MediaStream>();
        foreach (var width in new[] { 3840, 1920, 1280, 640 })
        {
            foreach (var codec in new[] { "h264", "hevc", "av1", "vp9" })
            {
                videos.Add(VideoStream(width, codec, "bt709"));
            }
        }

        videos.Add(VideoStream(3840, "hevc", Pq));
        videos.Add(VideoStream(3840, "hevc", Pq, hdr10Plus: true));
        videos.Add(VideoStream(3840, "hevc", Hlg));
        // Dolby Vision outside the spec on a PQ base layer: HDR of no known format.
        videos.Add(VideoStream(3840, "hevc", Pq, dvProfile: 8, dvCompatId: 6));
        foreach (var profile in BadgeCatalogue.KnownDvProfiles)
        {
            var parts = profile.Split('.');
            int? compatId = parts.Length > 1 ? int.Parse(parts[1], CultureInfo.InvariantCulture) : (profile == "7" ? 6 : 0);
            videos.Add(VideoStream(3840, "hevc", compatId == 4 ? Hlg : Pq, int.Parse(parts[0], CultureInfo.InvariantCulture), compatId));
        }

        MediaStream[] audios =
        [
            AudioStream("truehd", "Dolby TrueHD + Dolby Atmos", 8),
            AudioStream("dts", "DTS-HD MA + DTS:X", 6),
            AudioStream("aac", "LC", 2),
        ];

        // One version per audio track, so that every channel layout is the best of a version.
        var sources = videos.Select(v => new MediaSourceInfo { MediaStreams = [v] })
            .Concat(audios.Select(a => new MediaSourceInfo { MediaStreams = [a] }));
        return QualityDetectionService.MergeVersionBadges(sources, includeResolution: true)
            .Concat(QualityDetectionService.DetectLengthAnd3D(new VideoFacts([], TimeSpan.FromMinutes(90).Ticks, Is3D: true)))
            .Concat(QualityDetectionService.DetectRatings(7f, 70f))
            .Concat(new[] { "G", "PG", "PG-13", "R", "NC-17", "NR", "UNRATED", "TV-Y", "TV-Y7", "TV-G", "TV-PG", "TV-14", "TV-MA" }
                .SelectMany(r => QualityDetectionService.Detect(new ItemFacts(null, [], OfficialRating: r))));
    }

    private static readonly BadgeCategory[] ComputedPerItem = [BadgeCategory.Language, BadgeCategory.Subtitle, BadgeCategory.Library];

    // Both ways: a detected key missing here has no rank, text or image; an entry never detected is dead.
    [Fact]
    public void DetectedKeys_AreTheCatalogueKeys()
    {
        var detected = EveryDetectableBadge()
            .Where(b => !ComputedPerItem.Contains(b.Category))
            .Select(b => $"{b.Category}/{b.BadgeKey}")
            .ToHashSet();

        Assert.Equal(BadgeCatalogue.Entries.Select(e => $"{e.Category}/{e.Key}").Order(), detected.Order());
    }

    // A fresh installation looks like 3.3: generic HDR and Dolby Vision profiles off.
    [Theory]
    [InlineData(BadgeCategory.Resolution, "4k,1080p,720p,sd")]
    [InlineData(BadgeCategory.Hdr, "hdr10,hdr10plus,dv,hlg,3d")]
    [InlineData(BadgeCategory.Codec, "h264,hevc,av1,vp9")]
    [InlineData(BadgeCategory.Audio, "atmos,dtsx,truehd,dtshdma,7.1,5.1,stereo")]
    [InlineData(BadgeCategory.Runtime, "runtime")]
    [InlineData(BadgeCategory.Rating, "rating,critic")]
    [InlineData(BadgeCategory.Language, "")]
    public void DefaultOptions(BadgeCategory category, string expected)
    {
        Assert.Equal(expected, string.Join(",", BadgeCatalogue.DefaultOptions(category)));
    }

    [Theory]
    [InlineData("5.1", "badge-5_1.svg")]
    [InlineData("dvp8.1", "badge-dvp8_1.svg")]
    [InlineData("rating", "badge-rating.svg")]
    [InlineData("runtime", "")]
    public void FileName_FollowsTheBadgeKey(string key, string expected)
    {
        Assert.Equal(expected, BadgeCatalogue.Find(key)!.FileName);
    }
}
