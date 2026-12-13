using System.Text.Json;
using System.Xml.Serialization;
using Jellyfin.Plugin.JellyTag.Configuration;
using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.JellyTag.Tests.Configuration;

public class ConfigUpgradeTests
{
    [Fact]
    public void FreshConfiguration_IsConvertedOnce()
    {
        var config = new PluginConfiguration();

        Assert.True(config.Upgrade(userSettings: false));
        Assert.Equal(PluginConfiguration.CurrentConfigVersion, config.ConfigVersion);
        Assert.Equal(BadgeProfile.DefaultProfileId, Assert.Single(config.Profiles).Id);

        Assert.False(config.Upgrade(userSettings: false));
        Assert.Single(config.Profiles);
    }

    [Fact]
    public void CurrentFormat_IsOnlyRepaired()
    {
        var config = new PluginConfiguration { ConfigVersion = PluginConfiguration.CurrentConfigVersion };
        config.ExcludedLibraryIds.Add("aaa");

        Assert.False(config.Upgrade(userSettings: false));

        // The 3.x fields are no longer read: the exclusion is not turned into an assignment.
        Assert.Empty(config.LibraryAssignments);
        Assert.Equal(BadgeProfile.DefaultProfileId, Assert.Single(config.Profiles).Id);
    }

    // Jellyfin saves with XmlSerializer, which adds the saved items to the lists the constructor creates.
    [Fact]
    public void SavedConfiguration_LoadsWithoutDuplicates()
    {
        var config = new PluginConfiguration();
        config.Upgrade(userSettings: false);
        var serializer = new XmlSerializer(typeof(PluginConfiguration));

        using var writer = new StringWriter();
        serializer.Serialize(writer, config);
        using var reader = new StringReader(writer.ToString());
        var loaded = (PluginConfiguration)serializer.Deserialize(reader)!;

        Assert.Equal(PluginConfiguration.CurrentConfigVersion, loaded.ConfigVersion);
        var profile = Assert.Single(loaded.Profiles);
        Assert.Equal(4, profile.Images.Count);
        Assert.False(loaded.Upgrade(userSettings: false));
    }

    // The export of the configuration page, imported back.
    [Fact]
    public void Export_ImportsBackUnchanged()
    {
        var config = new PluginConfiguration();
        config.Upgrade(userSettings: false);

        var json = JsonSerializer.Serialize(config, SettingsJson.Export);
        var imported = JsonSerializer.Deserialize<PluginConfiguration>(json)!;

        Assert.False(imported.Upgrade(userSettings: false));
        Assert.Equal(json, JsonSerializer.Serialize(imported, SettingsJson.Export));
    }

    // An import or a hand-edited file can carry null instead of a list at any level.
    [Fact]
    public void NullLists_AreRepairedAsEmpty()
    {
        var json = """
            {
              "ConfigVersion": 1,
              "Profiles": [
                null,
                { "Id": "daeb47a3-cbe4-4455-9dd2-aa166fd7fcb1", "Images": [
                  null,
                  { "ImageType": 5, "Zones": null },
                  { "ImageType": 0, "Zones": [
                    null,
                    { "Position": 0, "Lines": null },
                    { "Position": 1, "Lines": [
                      null,
                      { "Panels": null },
                      { "Panels": [ null, { "Type": 0, "EnabledBadges": null, "BadgeTypeOverrides": null, "LanguageCodes": null } ] }
                    ] }
                  ] }
                ] },
                { "Name": "Anime", "Images": null }
              ],
              "LibraryAssignments": null,
              "CustomBadgeTexts": null
            }
            """;
        var config = JsonSerializer.Deserialize<PluginConfiguration>(json)!;

        config.Upgrade(userSettings: true);

        Assert.Empty(config.LibraryAssignments);
        Assert.Empty(config.CustomBadgeTexts);
        Assert.Equal(2, config.Profiles.Count);
        Assert.All(config.Profiles, p => Assert.Equal(4, p.Images.Count));
        var zone = Assert.Single(config.Profiles[0].Images[0].Zones);
        var panel = Assert.Single(Assert.Single(zone.Lines).Panels);
        Assert.Empty(panel.EnabledBadges);
        Assert.Empty(panel.BadgeTypeOverrides);
        Assert.Empty(panel.LanguageCodes);
    }

    [Fact]
    public void NullProfiles_GetTheDefaultProfile()
    {
        var config = JsonSerializer.Deserialize<PluginConfiguration>("""{ "ConfigVersion": 1, "Profiles": null }""")!;

        config.Upgrade(userSettings: true);

        Assert.Equal(BadgeProfile.DefaultProfileId, Assert.Single(config.Profiles).Id);
    }

    [Fact]
    public void Unconverted_NullExcludedLibraries_Converts()
    {
        var config = JsonSerializer.Deserialize<PluginConfiguration>("""{ "ExcludedLibraryIds": null }""")!;

        Assert.True(config.Upgrade(userSettings: true));
        Assert.Empty(config.LibraryAssignments);
    }

    private static string Xml(PluginConfiguration config)
    {
        using var writer = new StringWriter();
        new XmlSerializer(typeof(PluginConfiguration)).Serialize(writer, config);
        return writer.ToString();
    }

    // Once converted, the 3.x settings are no longer written; config-3.x-backup.json keeps them.
    [Fact]
    public void ConvertedSettings_LeaveThe3xFieldsOut()
    {
        var config = new PluginConfiguration();
        config.Upgrade(userSettings: false);

        var xml = Xml(config);
        var json = JsonSerializer.Serialize(config, SettingsJson.Export);

        Assert.Contains("<Profiles>", xml);
        Assert.DoesNotContain("<PosterConfig>", xml);
        Assert.DoesNotContain("<ExcludedLibraryIds", xml);
        Assert.DoesNotContain("<ThumbnailSameAsPoster>", xml);
        Assert.DoesNotContain("PosterConfig", json);
        Assert.DoesNotContain("Show4K", json);
    }

    private static string FixturePath(string name) =>
        Path.Combine(AppContext.BaseDirectory, "Configuration", "Fixtures", name);

    // The settings file of a 4.0.0 beta, as Jellyfin saved it.
    [Fact]
    public void BetaSettingsFile_KeepsDirectionAndPanelGap()
    {
        using var reader = File.OpenRead(FixturePath("config-4.0-beta.xml"));
        var config = (PluginConfiguration)new XmlSerializer(typeof(PluginConfiguration)).Deserialize(reader)!;

        Assert.True(config.Upgrade(userSettings: true));

        var images = Assert.Single(config.Profiles).Images;
        var poster = images.Single(i => i.ImageType == ImageType.Primary).Zones[0];
        var thumb = images.Single(i => i.ImageType == ImageType.Thumb).Zones[0];
        Assert.Equal(ZoneDirection.Horizontal, poster.Direction);
        Assert.Equal(0.375f, poster.PanelGapPercent);
        Assert.Equal(ZoneDirection.Vertical, thumb.Direction);
        Assert.Equal(0.5f, thumb.PanelGapPercent);
    }

    // The export of a 4.0.0 beta, which wrote the direction as a number.
    [Fact]
    public void BetaExport_KeepsDirectionAndPanelGap()
    {
        var config = JsonSerializer.Deserialize<PluginConfiguration>(File.ReadAllText(FixturePath("config-4.0-beta.json")))!;

        Assert.True(config.Upgrade(userSettings: true));

        var images = Assert.Single(config.Profiles).Images;
        var poster = images.Single(i => i.ImageType == ImageType.Primary).Zones[0];
        var thumb = images.Single(i => i.ImageType == ImageType.Thumb).Zones[0];
        Assert.Equal(ZoneDirection.Horizontal, poster.Direction);
        Assert.Equal(0.75f, poster.PanelGapPercent);
        Assert.Equal(ZoneDirection.Vertical, thumb.Direction);
        Assert.Equal(0.5f, thumb.PanelGapPercent);
    }

    // A beta page left open across the upgrade posts its settings through Jellyfin's API, with names.
    [Fact]
    public void BetaSettingsFromThePage_KeepDirectionAndPanelGap()
    {
        var json = """{"ConfigVersion":1,"Profiles":[{"Id":"daeb47a3-cbe4-4455-9dd2-aa166fd7fcb1","Images":[{"ImageType":0,"Zones":[{"Position":0,"Arrangement":"Rows","GroupGapPercent":0.75,"Lines":[{"Panels":[{"Type":"Resolution"}]}]}]}]}]}""";
        var options = new JsonSerializerOptions { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };
        var config = JsonSerializer.Deserialize<PluginConfiguration>(json, options)!;

        Assert.True(config.Upgrade(userSettings: true));

        var zone = config.Profiles.Single().Images.Single(i => i.ImageType == ImageType.Primary).Zones.Single();
        Assert.Equal(ZoneDirection.Horizontal, zone.Direction);
        Assert.Equal(0.75f, zone.PanelGapPercent);
    }

    [Fact]
    public void BetaSettings_AreSavedWithTheNewNames()
    {
        var config = JsonSerializer.Deserialize<PluginConfiguration>(File.ReadAllText(FixturePath("config-4.0-beta.json")))!;
        config.Upgrade(userSettings: true);

        var xml = Xml(config);
        var json = JsonSerializer.Serialize(config, SettingsJson.Export);

        Assert.Contains("<Direction>Horizontal</Direction>", xml);
        Assert.Contains("<PanelGapPercent>0.75</PanelGapPercent>", xml);
        foreach (var text in new[] { xml, json })
        {
            Assert.DoesNotContain("Arrangement", text);
            Assert.DoesNotContain("GroupGapPercent", text);
            Assert.DoesNotContain("Rows", text);
            Assert.DoesNotContain("Columns", text);
        }
    }

    // A file that is not converted yet keeps them: they are what the conversion reads.
    [Fact]
    public void UnconvertedSettings_KeepThe3xFields()
    {
        Assert.Contains("<PosterConfig>", Xml(new PluginConfiguration()));
    }
}
