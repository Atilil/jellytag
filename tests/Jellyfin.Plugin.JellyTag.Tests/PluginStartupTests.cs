using System.Xml.Serialization;
using Jellyfin.Plugin.JellyTag.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Model.Serialization;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellyTag.Tests;

public sealed class PluginStartupTests : IDisposable
{
    private readonly TestPaths _paths = new();
    private readonly CapturingLogger _logger = new();

    private string ConfigFile => Path.Combine(_paths.PluginConfigurationsPath, "Jellyfin.Plugin.JellyTag.xml");

    public void Dispose() => Directory.Delete(_paths.Root, true);

    private readonly TestXmlSerializer _serializer = new();

    private Plugin Start() => new(_paths, _serializer, _logger);

    private static bool IsConversionLog(string message) => message.StartsWith("Converted the JellyTag settings", StringComparison.Ordinal);

    [Fact]
    public void FreshInstall_SavesTheCurrentFormatSilently()
    {
        var plugin = Start();

        Assert.False(File.Exists(plugin.BackupFilePath));
        Assert.DoesNotContain(_logger.Messages, IsConversionLog);
        var saved = Load();
        Assert.Equal(PluginConfiguration.CurrentConfigVersion, saved.ConfigVersion);
        Assert.Equal(BadgeProfile.DefaultProfileId, Assert.Single(saved.Profiles).Id);
        Assert.All(AudioPanels(saved), p => Assert.Equal(BadgeDisplayMode.Highest, p.ShowMode));
    }

    [Fact]
    public void Settings3x_AudioHighest_BecomesDefaultTrack()
    {
        Save(new PluginConfiguration());

        Start();

        Assert.All(AudioPanels(Load()), p => Assert.Equal(BadgeDisplayMode.DefaultTrack, p.ShowMode));
    }

    [Fact]
    public void Settings3x_AreBackedUpConvertedAndReported()
    {
        var v3 = new PluginConfiguration();
        v3.ExcludedLibraryIds.Add("aaa");
        Save(v3);

        var plugin = Start();

        Assert.Contains("\"aaa\"", File.ReadAllText(plugin.BackupFilePath), StringComparison.Ordinal);
        Assert.Contains(_logger.Messages, IsConversionLog);
        var saved = Load();
        Assert.Equal(PluginConfiguration.CurrentConfigVersion, saved.ConfigVersion);
        var assignment = Assert.Single(saved.LibraryAssignments);
        Assert.Equal("aaa", assignment.LibraryId);
        Assert.Null(assignment.ProfileId);
    }

    [Fact]
    public void CurrentSettings_AreLeftAlone()
    {
        var current = new PluginConfiguration();
        current.Upgrade(userSettings: false);
        Save(current);
        File.AppendAllText(ConfigFile, "<!-- not rewritten -->");

        var plugin = Start();

        Assert.False(File.Exists(plugin.BackupFilePath));
        Assert.DoesNotContain(_logger.Messages, IsConversionLog);
        Assert.EndsWith("<!-- not rewritten -->", File.ReadAllText(ConfigFile), StringComparison.Ordinal);
    }

    // The beta already converted the 3.x settings: config-3.x-backup.json would hold beta settings.
    [Fact]
    public void BetaSettings_AreRewrittenWithoutBackup()
    {
        Directory.CreateDirectory(_paths.PluginConfigurationsPath);
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Configuration", "Fixtures", "config-4.0-beta.xml"), ConfigFile);

        var plugin = Start();

        Assert.False(File.Exists(plugin.BackupFilePath));
        Assert.DoesNotContain(_logger.Messages, IsConversionLog);
        var text = File.ReadAllText(ConfigFile);
        Assert.DoesNotContain("<Arrangement>", text, StringComparison.Ordinal);
        Assert.Contains("<Direction>Horizontal</Direction>", text, StringComparison.Ordinal);
        Assert.Equal(PluginConfiguration.CurrentConfigVersion, Load().ConfigVersion);
    }

    // Jellyfin replaces an unreadable file with the defaults: the settings are lost before the plugin
    // runs, and a backup of the defaults would claim otherwise.
    [Fact]
    public void UnreadableSettings_AreNotBackedUp()
    {
        Directory.CreateDirectory(_paths.PluginConfigurationsPath);
        File.WriteAllText(ConfigFile, "<PluginConfiguration><Enabled>tru");

        var plugin = Start();

        Assert.False(File.Exists(plugin.BackupFilePath));
        Assert.DoesNotContain(_logger.Messages, IsConversionLog);
        Assert.Equal(PluginConfiguration.CurrentConfigVersion, Load().ConfigVersion);
    }

    private static IEnumerable<BadgePanel> AudioPanels(PluginConfiguration config)
    {
        var panels = config.Profiles.SelectMany(p => p.Images).SelectMany(i => i.Zones)
            .SelectMany(z => z.Lines).SelectMany(l => l.Panels).Where(p => p.Type == BadgeCategory.Audio).ToList();
        Assert.NotEmpty(panels);
        return panels;
    }

    private void Save(PluginConfiguration config)
    {
        Directory.CreateDirectory(_paths.PluginConfigurationsPath);
        _serializer.SerializeToFile(config, ConfigFile);
    }

    private PluginConfiguration Load() => (PluginConfiguration)_serializer.DeserializeFromFile(typeof(PluginConfiguration), ConfigFile);

    // A missing or unreadable file must throw, as with Jellyfin's serializer: that is what makes
    // BasePlugin save the defaults.
    private sealed class TestXmlSerializer : IXmlSerializer
    {
        public object DeserializeFromStream(Type type, Stream stream) => new XmlSerializer(type).Deserialize(stream)!;

        public void SerializeToStream(object obj, Stream stream) => new XmlSerializer(obj.GetType()).Serialize(stream, obj);

        public void SerializeToFile(object obj, string file)
        {
            using var stream = File.Create(file);
            SerializeToStream(obj, stream);
        }

        public object DeserializeFromFile(Type type, string file)
        {
            using var stream = File.OpenRead(file);
            return DeserializeFromStream(type, stream);
        }

        public object DeserializeFromBytes(Type type, byte[] buffer)
        {
            using var stream = new MemoryStream(buffer);
            return DeserializeFromStream(type, stream);
        }
    }

    private sealed class TestPaths : IApplicationPaths
    {
        public string Root { get; } = Directory.CreateTempSubdirectory("jellytag-tests-").FullName;

        public string ProgramDataPath => Root;
        public string WebPath => Path.Combine(Root, "web");
        public string ProgramSystemPath => Root;
        public string DataPath => Path.Combine(Root, "data");
        public string ImageCachePath => Path.Combine(CachePath, "images");
        public string PluginsPath => Path.Combine(Root, "plugins");
        public string PluginConfigurationsPath => Path.Combine(PluginsPath, "configurations");
        public string LogDirectoryPath => Path.Combine(Root, "log");
        public string ConfigurationDirectoryPath => Path.Combine(Root, "config");
        public string SystemConfigurationFilePath => Path.Combine(ConfigurationDirectoryPath, "system.xml");
        public string CachePath => Path.Combine(Root, "cache");
        public string TempDirectory => Path.Combine(Root, "temp");
        public string VirtualDataPath => DataPath;
        public string TrickplayPath => Path.Combine(DataPath, "trickplay");
        public string BackupPath => Path.Combine(DataPath, "backups");

        public void MakeSanityCheckOrThrow()
        {
        }

        public void CreateAndCheckMarker(string path, string markerName, bool recursive = false)
        {
        }
    }

    private sealed class CapturingLogger : ILogger<Plugin>
    {
        public List<string> Messages { get; } = new();

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Messages.Add(formatter(state, exception));
    }
}
