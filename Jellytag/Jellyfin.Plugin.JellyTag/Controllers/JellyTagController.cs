using System.Text.Json;
using System.Text.RegularExpressions;
using Jellyfin.Plugin.JellyTag.Configuration;
using Jellyfin.Plugin.JellyTag.Services;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.JellyTag.Controllers;

/// <summary>
/// Controller for JellyTag plugin admin and debug endpoints.
/// </summary>
[ApiController]
[Route("JellyTag")]
public partial class JellyTagController : ControllerBase
{
    private readonly IImageCacheService _cacheService;
    private readonly IImageOverlayService _overlayService;
    private readonly IQualityDetectionService _qualityService;
    private readonly ILibraryManager _libraryManager;
    private readonly BadgeImages _badgeImages;

    [GeneratedRegex(@"^[a-zA-Z0-9._-]+$")]
    private static partial Regex SafeBadgeKeyRegex();

    /// <summary>
    /// Initializes a new instance of the <see cref="JellyTagController"/> class.
    /// </summary>
    public JellyTagController(
        IImageCacheService cacheService,
        IImageOverlayService overlayService,
        IQualityDetectionService qualityService,
        ILibraryManager libraryManager,
        BadgeImages badgeImages)
    {
        _cacheService = cacheService;
        _overlayService = overlayService;
        _qualityService = qualityService;
        _libraryManager = libraryManager;
        _badgeImages = badgeImages;
    }

    /// <summary>
    /// Settings a new panel or zone starts with on the configuration page, per image type.
    /// </summary>
    [HttpGet("PanelDefaults")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<Dictionary<ImageType, PanelDefaults>> GetPanelDefaults() =>
        ProfileImageConfig.SupportedImageTypes.ToDictionary(t => t, PanelDefaults.For);

    /// <summary>
    /// The badge options of each category of fixed badges, with their badges, for the configuration page.
    /// </summary>
    [HttpGet("Catalogue")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetCatalogue() =>
        Ok(BadgeCatalogue.OptionsByCategory());

    /// <summary>
    /// Draws a profile that is not saved yet on the image an item shows on a tab of the configuration
    /// page, as the server would serve it. Nothing is saved or cached, and the profile applies whatever
    /// library the item is in. An image that would get no badges comes back unchanged.
    /// </summary>
    [HttpPost("Preview")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Preview([FromBody] PreviewRequest request)
    {
        var config = Plugin.Instance?.Configuration;
        if (config == null)
        {
            return BadRequest("Plugin not loaded");
        }

        if (request.Profile?.Images == null)
        {
            return BadRequest("No settings to preview");
        }

        var item = _libraryManager.GetItemById(request.ItemId);
        if (item == null)
        {
            return NotFound("This item has no such image");
        }

        // Custom texts and the assignment table being edited are not saved yet: the request carries them.
        var (read, drawing) = ImageBadges.ForPreview(
            item,
            request.ImageType,
            request.Profile,
            LibraryBadges.LibrariesOf(_libraryManager, item),
            request.LibraryAssignments ?? config.LibraryAssignments,
            request.CustomBadgeTexts ?? config.CustomBadgeTexts,
            _qualityService,
            _overlayService);

        // Images Jellyfin has not downloaded yet only have a remote URL.
        var image = item.GetImageInfo(read, request.ImageIndex);
        if (image == null || !image.IsLocalFile || !System.IO.File.Exists(image.Path))
        {
            return NotFound("This item has no such image");
        }

        if (drawing == null)
        {
            return PhysicalFile(image.Path, MimeTypes.GetMimeType(image.Path));
        }

        await using var original = System.IO.File.OpenRead(image.Path);
        var (stream, contentType, _) = await _overlayService.AddBadgeOverlaysAsync(original, drawing.Badges, drawing.Settings).ConfigureAwait(false);
        return File(stream, contentType);
    }

    /// <summary>
    /// Clears the image cache.
    /// </summary>
    [HttpPost("ClearCache")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult ClearCache()
    {
        _cacheService.ClearCache();
        _qualityService.ClearBadgeCache();
        return NoContent();
    }

    /// <summary>
    /// Gets cache statistics.
    /// </summary>
    [HttpGet("CacheStats")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetCacheStats()
    {
        var stats = _cacheService.GetCacheStats();
        return Ok(new
        {
            FileCount = stats.FileCount,
            TotalSizeMB = Math.Round(stats.TotalSizeBytes / (1024.0 * 1024.0), 2),
            OldestEntry = stats.OldestEntry,
            NewestEntry = stats.NewestEntry
        });
    }

    /// <summary>
    /// Gets the plugin status.
    /// </summary>
    [HttpGet("Status")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetStatus()
    {
        var config = Plugin.Instance?.Configuration;
        var images = config?.Profiles.FirstOrDefault(p => p.Id == BadgeProfile.DefaultProfileId)?.Images;
        bool IsEnabled(ImageType type) => images?.FirstOrDefault(i => i.ImageType == type)?.Enabled ?? false;
        return Ok(new
        {
            Enabled = config?.Enabled ?? false,
            PosterEnabled = IsEnabled(ImageType.Primary),
            ThumbnailEnabled = IsEnabled(ImageType.Thumb),
            ThumbnailSameAsPoster = images?.FirstOrDefault(i => i.ImageType == ImageType.Thumb)?.SameAs == ImageType.Primary,
            OutputFormat = config?.OutputFormat.ToString() ?? "Jpeg"
        });
    }

    /// <summary>
    /// Debug endpoint to list embedded resources.
    /// </summary>
    [HttpGet("Debug/Resources")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetResources()
    {
        var assembly = System.Reflection.Assembly.GetExecutingAssembly();
        var resources = assembly.GetManifestResourceNames();
        return Ok(new
        {
            AssemblyName = assembly.FullName,
            Resources = resources
        });
    }

    /// <summary>
    /// Debug endpoint to get a raw badge image.
    /// </summary>
    [HttpGet("Debug/Badge/{quality}")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetBadge(string quality)
    {
        var fileName = BadgeCatalogue.Find(quality)?.FileName;
        if (string.IsNullOrEmpty(fileName))
            return NotFound("Invalid quality");

        var image = _badgeImages.Find(Path.GetFileNameWithoutExtension(fileName));
        return image == null ? NotFound($"No image for {fileName}") : File(image.Data, image.ContentType);
    }

    /// <summary>
    /// Uploads a custom badge to override the default badge for a given key.
    /// Accepts PNG, JPEG, and SVG files.
    /// </summary>
    [HttpPost("CustomBadge/{badgeKey}")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadCustomBadge(string badgeKey, IFormFile file)
    {
        if (!SafeBadgeKeyRegex().IsMatch(badgeKey))
        {
            return BadRequest("Invalid badge key");
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest("No file uploaded");
        }

        const long maxFileSize = 5 * 1024 * 1024; // 5 MB
        if (file.Length > maxFileSize)
        {
            return BadRequest("File too large. Maximum size is 5 MB.");
        }

        var format = BadgeImage.FormatOf(file.ContentType);

        if (format == null)
        {
            return BadRequest("Only PNG, JPEG, and SVG files are accepted");
        }

        var content = file.OpenReadStream();
        await using (content.ConfigureAwait(false))
        {
            await _badgeImages.SaveCustomAsync(BadgeCatalogue.FileStem(badgeKey), format.Value, content).ConfigureAwait(false);
        }

        _overlayService.ReloadBadges();
        _cacheService.ClearCache();

        return NoContent();
    }

    /// <summary>
    /// Deletes a custom badge override, reverting to the default embedded badge.
    /// </summary>
    [HttpDelete("CustomBadge/{badgeKey}")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult DeleteCustomBadge(string badgeKey)
    {
        if (!SafeBadgeKeyRegex().IsMatch(badgeKey))
        {
            return BadRequest("Invalid badge key");
        }

        if (!_badgeImages.DeleteCustom(BadgeCatalogue.FileStem(badgeKey)))
        {
            return NotFound("Custom badge not found");
        }

        _overlayService.ReloadBadges();
        _cacheService.ClearCache();

        return NoContent();
    }

    /// <summary>
    /// Lists all custom badge overrides, as file stems ("badge-5_1", "flag-eng").
    /// </summary>
    [HttpGet("CustomBadges")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetCustomBadges()
    {
        return Ok(_badgeImages.CustomStems());
    }

    /// <summary>
    /// Lists the language codes that have a flag, for the custom badge gallery.
    /// </summary>
    [HttpGet("Flags")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetFlags()
    {
        return Ok(QualityDetectionService.KnownFlagCodes.Order(StringComparer.Ordinal).ToArray());
    }

    /// <summary>
    /// Serves the image a badge is drawn from: its custom badge if present, otherwise the badge pack's.
    /// </summary>
    [HttpGet("BadgePreview/{badgeKey}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetBadgePreview(string badgeKey)
    {
        if (!SafeBadgeKeyRegex().IsMatch(badgeKey))
        {
            return BadRequest("Invalid badge key");
        }

        var image = _badgeImages.Find(BadgeCatalogue.FileStem(badgeKey));
        return image == null ? NotFound() : File(image.Data, image.ContentType);
    }

    /// <summary>
    /// Exports the plugin configuration as a JSON file.
    /// </summary>
    [HttpGet("ExportConfig")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult ExportConfig()
    {
        var plugin = Plugin.Instance;
        if (plugin == null)
        {
            return BadRequest("Plugin not loaded");
        }

        var json = JsonSerializer.SerializeToUtf8Bytes(plugin.Configuration, SettingsJson.Export);
        return File(json, "application/json", "jellytag-config.json");
    }

    /// <summary>
    /// Imports a plugin configuration from a JSON file.
    /// </summary>
    [HttpPost("ImportConfig")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ImportConfig(IFormFile file)
    {
        var plugin = Plugin.Instance;
        if (plugin == null)
        {
            return BadRequest("Plugin not loaded");
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest("No file uploaded");
        }

        const long maxFileSize = 1 * 1024 * 1024; // 1 MB
        if (file.Length > maxFileSize)
        {
            return BadRequest("File too large. Maximum size is 1 MB.");
        }

        PluginConfiguration? imported;
        try
        {
            using var stream = file.OpenReadStream();
            imported = await JsonSerializer.DeserializeAsync<PluginConfiguration>(stream).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            return BadRequest("Invalid JSON format");
        }

        if (imported == null)
        {
            return BadRequest("Invalid configuration file");
        }

        // UpdateConfiguration upgrades again, but by then the settings are known to convert: a file
        // that cannot be converted is the uploader's error, not the server's.
        try
        {
            imported.Upgrade(userSettings: true);
        }
        catch (Exception ex)
        {
            return BadRequest($"Invalid configuration file: {ex.Message}");
        }

        plugin.UpdateConfiguration(imported);
        _cacheService.ClearCache();
        _qualityService.ClearBadgeCache();
        _overlayService.ReloadBadges();

        return NoContent();
    }

    /// <summary>
    /// Resets all plugin configuration to defaults.
    /// </summary>
    [HttpPost("ResetConfig")]
    [Authorize(Policy = "RequiresElevation")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult ResetConfig()
    {
        var plugin = Plugin.Instance;
        if (plugin == null)
        {
            return BadRequest("Plugin not loaded");
        }

        plugin.UpdateConfiguration(Configuration.PluginConfiguration.CreateDefault());
        _cacheService.ClearCache();
        _qualityService.ClearBadgeCache();
        _overlayService.ReloadBadges();

        return NoContent();
    }
}

/// <summary>
/// An item, a tab of the configuration page, and the settings to preview on it.
/// </summary>
public class PreviewRequest
{
    public Guid ItemId { get; set; }
    /// <summary>
    /// The tab of the configuration page: the image type whose settings are previewed.
    /// </summary>
    public ImageType ImageType { get; set; } = ImageType.Primary;
    public int ImageIndex { get; set; }

    /// <summary>
    /// The profile being edited.
    /// </summary>
    public BadgeProfile Profile { get; set; } = new();

    /// <summary>
    /// Custom badge texts being edited. Null uses the saved ones.
    /// </summary>
    public List<BadgeTextOverride>? CustomBadgeTexts { get; set; }

    /// <summary>
    /// Assignment table being edited, which orders the library badges. Null uses the saved one.
    /// </summary>
    public List<LibraryAssignment>? LibraryAssignments { get; set; }
}
