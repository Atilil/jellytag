using System.Text.Json;
using Jellyfin.Plugin.JellyTag.Configuration;

namespace Jellyfin.Plugin.JellyTag.Tests.Configuration;

public sealed class ConfigBackupTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 13, 15, 4, 5, DateTimeKind.Local);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "jellytag-backup-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    private static PluginConfiguration V3Config(string excludedLibrary)
    {
        var config = new PluginConfiguration();
        config.ExcludedLibraryIds.Add(excludedLibrary);
        return config;
    }

    // Read the way JellyTagController.ImportConfig reads an export.
    private static PluginConfiguration Import(string path) =>
        JsonSerializer.Deserialize<PluginConfiguration>(File.ReadAllText(path))!;

    [Fact]
    public void FirstConversion_WritesTheUsualFileName()
    {
        var path = ConfigBackup.Write(_folder, V3Config("aaa"), Now);

        Assert.Equal(Path.Combine(_folder, "config-3.x-backup.json"), path);
        Assert.Equal(new[] { "aaa" }, Import(path).ExcludedLibraryIds);
    }

    [Fact]
    public void LaterConversion_WritesANewFile_AndKeepsTheOldest()
    {
        var first = ConfigBackup.Write(_folder, V3Config("aaa"), Now);

        var second = ConfigBackup.Write(_folder, V3Config("bbb"), Now);

        Assert.Equal(Path.Combine(_folder, "config-3.x-backup-20261213-150405.json"), second);
        Assert.Equal(new[] { "aaa" }, Import(first).ExcludedLibraryIds);
        Assert.Equal(new[] { "bbb" }, Import(second).ExcludedLibraryIds);
    }

    [Fact]
    public void SameSecond_NeverOverwrites()
    {
        ConfigBackup.Write(_folder, V3Config("aaa"), Now);
        var second = ConfigBackup.Write(_folder, V3Config("bbb"), Now);

        var third = ConfigBackup.Write(_folder, V3Config("ccc"), Now);

        Assert.Equal(Path.Combine(_folder, "config-3.x-backup-20261213-150405-2.json"), third);
        Assert.Equal(new[] { "bbb" }, Import(second).ExcludedLibraryIds);
        Assert.Equal(new[] { "ccc" }, Import(third).ExcludedLibraryIds);
    }
}
