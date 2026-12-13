using System.Reflection;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellyTag.Services;

/// <summary>
/// File format of a badge image.
/// </summary>
public enum BadgeImageFormat
{
    /// <summary>SVG, drawn at any size.</summary>
    Svg,

    /// <summary>PNG.</summary>
    Png,

    /// <summary>JPEG.</summary>
    Jpeg
}

/// <summary>
/// The content of one badge image.
/// </summary>
/// <param name="Data">The file content.</param>
/// <param name="Format">The file format.</param>
public sealed record BadgeImage(byte[] Data, BadgeImageFormat Format)
{
    // Searched in this order: an SVG badge wins over a PNG one. A format's first extension is the one written.
    internal static readonly (BadgeImageFormat Format, string Extension, string ContentType)[] FileTypes =
    {
        (BadgeImageFormat.Svg, ".svg", "image/svg+xml"),
        (BadgeImageFormat.Png, ".png", "image/png"),
        (BadgeImageFormat.Jpeg, ".jpg", "image/jpeg"),
        (BadgeImageFormat.Jpeg, ".jpeg", "image/jpeg")
    };

    /// <summary>
    /// Gets the MIME type of the image.
    /// </summary>
    public string ContentType => FileTypes.First(t => t.Format == Format).ContentType;

    /// <summary>
    /// The format of an image from its MIME type, or null for a format badges cannot use.
    /// </summary>
    /// <param name="contentType">The MIME type, such as "image/png".</param>
    /// <returns>The format, or null.</returns>
    public static BadgeImageFormat? FormatOf(string contentType)
    {
        foreach (var type in FileTypes)
        {
            if (string.Equals(type.ContentType, contentType, StringComparison.OrdinalIgnoreCase))
            {
                return type.Format;
            }
        }

        return null;
    }
}

/// <summary>
/// The badge images of the server: finds the image of a badge, custom badge first, then the badge
/// pack, then the default pack; stores, deletes and lists custom badges. Badges are named by their
/// file stem (<see cref="Configuration.BadgeCatalogue.FileStem"/>).
/// </summary>
public sealed class BadgeImages
{
    private readonly string _customFolder;
    private readonly IBadgePack _pack;
    private readonly ILogger<BadgeImages> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BadgeImages"/> class, with the default pack.
    /// </summary>
    /// <param name="customFolder">The folder that holds the custom badges; it may not exist yet.</param>
    /// <param name="logger">The logger.</param>
    public BadgeImages(string customFolder, ILogger<BadgeImages> logger)
        : this(customFolder, EmbeddedBadgePack.Default, logger)
    {
    }

    internal BadgeImages(string customFolder, IBadgePack pack, ILogger<BadgeImages> logger)
    {
        _customFolder = customFolder;
        _pack = pack;
        _logger = logger;
    }

    /// <summary>
    /// The folder that holds the custom badges, inside the plugin data folder.
    /// </summary>
    /// <param name="dataFolder">The plugin data folder (<see cref="Plugin.BadgeFolderPath"/>).</param>
    /// <returns>The custom badge folder.</returns>
    public static string CustomFolderIn(string dataFolder) => Path.Combine(dataFolder, "custom-badges");

    /// <summary>
    /// The images a badge can be drawn from, best first: its custom badge, then its image in the
    /// badge pack, then in the default pack. A caller that cannot decode one moves to the next.
    /// </summary>
    /// <param name="stem">The badge's file stem, such as "badge-4k" or "flag-eng".</param>
    /// <returns>The candidate images, read lazily.</returns>
    public IEnumerable<BadgeImage> Candidates(string stem)
    {
        foreach (var (format, extension, _) in BadgeImage.FileTypes)
        {
            var custom = ReadCustom(Path.Combine(_customFolder, stem + extension), format);
            if (custom != null)
            {
                yield return custom;
            }
        }

        foreach (var image in _pack.Find(stem))
        {
            yield return image;
        }

        if (_pack != EmbeddedBadgePack.Default)
        {
            foreach (var image in EmbeddedBadgePack.Default.Find(stem))
            {
                yield return image;
            }
        }
    }

    /// <summary>
    /// The image a badge is drawn from, or null when it has none.
    /// </summary>
    /// <param name="stem">The badge's file stem.</param>
    /// <returns>The first of <see cref="Candidates"/>.</returns>
    public BadgeImage? Find(string stem) => Candidates(stem).FirstOrDefault();

    // An unreadable custom badge must not hide the pack's image behind it.
    private BadgeImage? ReadCustom(string path, BadgeImageFormat format)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return new BadgeImage(File.ReadAllBytes(path), format);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Failed to read the custom badge {Path}", path);
            return null;
        }
    }

    /// <summary>
    /// Stores a custom badge, replacing the one the badge had in any format.
    /// </summary>
    /// <param name="stem">The badge's file stem.</param>
    /// <param name="format">The format of the content.</param>
    /// <param name="content">The image file.</param>
    /// <returns>A task that completes once the file is written.</returns>
    public async Task SaveCustomAsync(string stem, BadgeImageFormat format, Stream content)
    {
        Directory.CreateDirectory(_customFolder);
        DeleteCustom(stem);

        var extension = BadgeImage.FileTypes.First(t => t.Format == format).Extension;
        var stream = new FileStream(Path.Combine(_customFolder, stem + extension), FileMode.Create);
        await using (stream.ConfigureAwait(false))
        {
            await content.CopyToAsync(stream).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Deletes the custom badge of a badge, in every format: the badge pack draws it again.
    /// </summary>
    /// <param name="stem">The badge's file stem.</param>
    /// <returns>Whether the badge had a custom badge.</returns>
    public bool DeleteCustom(string stem)
    {
        var found = false;
        foreach (var (_, extension, _) in BadgeImage.FileTypes)
        {
            var path = Path.Combine(_customFolder, stem + extension);
            if (File.Exists(path))
            {
                File.Delete(path);
                found = true;
            }
        }

        return found;
    }

    /// <summary>
    /// The file stems of the badges that have a custom badge ("badge-5_1", "flag-eng").
    /// </summary>
    /// <returns>Each stem once.</returns>
    public IReadOnlyList<string> CustomStems()
    {
        if (!Directory.Exists(_customFolder))
        {
            return Array.Empty<string>();
        }

        return Directory.EnumerateFiles(_customFolder)
            .Where(f => BadgeImage.FileTypes.Any(t => string.Equals(t.Extension, Path.GetExtension(f), StringComparison.OrdinalIgnoreCase)))
            .Select(f => Path.GetFileNameWithoutExtension(f))
            .Where(stem => stem.StartsWith("badge-", StringComparison.Ordinal) || stem.StartsWith("flag-", StringComparison.Ordinal))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}

/// <summary>
/// A set of badge images chosen for the whole server.
/// </summary>
internal interface IBadgePack
{
    /// <summary>
    /// The images of a badge in this pack, best first; none when the pack does not draw it.
    /// </summary>
    /// <param name="stem">The badge's file stem.</param>
    /// <returns>The images, read lazily.</returns>
    IEnumerable<BadgeImage> Find(string stem);
}

/// <summary>
/// A badge pack whose images are embedded in the plugin.
/// </summary>
internal sealed class EmbeddedBadgePack : IBadgePack
{
    private const string AssetsMarker = ".Assets.";

    private readonly Assembly _assembly = typeof(EmbeddedBadgePack).Assembly;

    // File name ("badge-4k.svg") to resource name.
    private readonly Dictionary<string, string> _resources;

    private EmbeddedBadgePack()
    {
        _resources = _assembly.GetManifestResourceNames()
            .Where(name => name.Contains(AssetsMarker, StringComparison.Ordinal))
            .ToDictionary(
                name => name[(name.IndexOf(AssetsMarker, StringComparison.Ordinal) + AssetsMarker.Length)..],
                name => name,
                StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets the default pack: the badges JellyTag ships.
    /// </summary>
    public static EmbeddedBadgePack Default { get; } = new();

    /// <inheritdoc />
    public IEnumerable<BadgeImage> Find(string stem)
    {
        foreach (var (format, extension, _) in BadgeImage.FileTypes)
        {
            if (_resources.TryGetValue(stem + extension, out var resource))
            {
                using var stream = _assembly.GetManifestResourceStream(resource);
                if (stream != null)
                {
                    using var copy = new MemoryStream();
                    stream.CopyTo(copy);
                    yield return new BadgeImage(copy.ToArray(), format);
                }
            }
        }
    }
}
