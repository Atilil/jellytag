using System.Globalization;
using System.Text.Json;

namespace Jellyfin.Plugin.JellyTag.Configuration;

/// <summary>
/// Copy of the settings taken before they are converted to the current format. It can be imported
/// back into JellyTag 3.x after a downgrade.
/// </summary>
internal static class ConfigBackup
{
    /// <summary>
    /// Name of the first backup, the one the release notes point to.
    /// </summary>
    internal const string FileName = "config-3.x-backup.json";

    /// <summary>
    /// Writes <paramref name="config"/> into <paramref name="folder"/> without replacing any earlier
    /// backup: after a downgrade and a new upgrade, both the oldest and the latest 3.x settings are kept.
    /// </summary>
    /// <param name="folder">Folder of the backups, created when missing.</param>
    /// <param name="config">Settings to save, still in their earlier format.</param>
    /// <param name="now">Time stamped on the name when the first backup already exists.</param>
    /// <returns>The path of the file written.</returns>
    internal static string Write(string folder, PluginConfiguration config, DateTime now)
    {
        Directory.CreateDirectory(folder);

        // Same format as the export of the configuration page, so that the import reads it.
        var json = JsonSerializer.SerializeToUtf8Bytes(config, new JsonSerializerOptions { WriteIndented = true });

        var path = FreePath(folder, now);
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        file.Write(json);
        return path;
    }

    private static string FreePath(string folder, DateTime now)
    {
        var path = Path.Combine(folder, FileName);
        var stamped = Path.GetFileNameWithoutExtension(FileName) + "-" + now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        for (var n = 1; File.Exists(path); n++)
        {
            path = Path.Combine(folder, (n == 1 ? stamped : stamped + "-" + n.ToString(CultureInfo.InvariantCulture)) + ".json");
        }

        return path;
    }
}
