using Jellyfin.Plugin.JellyTag.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace Jellyfin.Plugin.JellyTag.Tests.Services;

public sealed class BadgeImagesTests : IDisposable
{
    private static readonly byte[] PngBytes = { 0x89, 0x50, 0x4E, 0x47, 1, 2, 3 };

    private readonly string _customFolder = Path.Combine(Path.GetTempPath(), "jellytag-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_customFolder))
        {
            Directory.Delete(_customFolder, true);
        }
    }

    [Fact]
    public void CustomPng_WinsOverTheEmbeddedSvg()
    {
        Directory.CreateDirectory(_customFolder);
        File.WriteAllBytes(Path.Combine(_customFolder, "badge-4k.png"), PngBytes);
        var images = NewImages();

        var image = images.Find("badge-4k");

        Assert.NotNull(image);
        Assert.Equal(BadgeImageFormat.Png, image.Format);
        Assert.Equal(PngBytes, image.Data);
    }

    [Fact]
    public void BadgeMissingFromThePack_ComesFromTheDefaultPack()
    {
        var pack = new FakePack("badge-4k", new BadgeImage(PngBytes, BadgeImageFormat.Png));
        var images = new BadgeImages(_customFolder, pack, NullLogger<BadgeImages>.Instance);

        var fromPack = images.Find("badge-4k");
        var fromDefault = images.Find("badge-1080p");

        Assert.NotNull(fromPack);
        Assert.Equal(PngBytes, fromPack.Data);
        Assert.NotNull(fromDefault);
        Assert.Equal(BadgeImageFormat.Svg, fromDefault.Format);
    }

    [Fact]
    public async Task DeletingACustomBadge_BringsTheDefaultBack()
    {
        var images = NewImages();
        await images.SaveCustomAsync("badge-4k", BadgeImageFormat.Png, new MemoryStream(PngBytes));
        Assert.Equal(new[] { "badge-4k" }, images.CustomStems());

        var deleted = images.DeleteCustom("badge-4k");

        Assert.True(deleted);
        Assert.Empty(images.CustomStems());
        Assert.Equal(BadgeImageFormat.Svg, images.Find("badge-4k")?.Format);
    }

    [Fact]
    public async Task SavingACustomBadge_ReplacesTheOneInAnotherFormat()
    {
        var images = NewImages();
        await images.SaveCustomAsync("flag-eng", BadgeImageFormat.Svg, new MemoryStream("<svg/>"u8.ToArray()));

        await images.SaveCustomAsync("flag-eng", BadgeImageFormat.Png, new MemoryStream(PngBytes));

        Assert.Equal(PngBytes, images.Find("flag-eng")?.Data);
        Assert.Equal(new[] { "flag-eng" }, images.CustomStems());
    }

    [Fact]
    public void DeletingAMissingCustomBadge_ReportsIt()
    {
        Assert.False(NewImages().DeleteCustom("badge-4k"));
    }

    private BadgeImages NewImages() => new(_customFolder, NullLogger<BadgeImages>.Instance);

    private sealed class FakePack(string stem, BadgeImage image) : IBadgePack
    {
        public IEnumerable<BadgeImage> Find(string badgeStem) =>
            badgeStem == stem ? new[] { image } : Array.Empty<BadgeImage>();
    }
}
