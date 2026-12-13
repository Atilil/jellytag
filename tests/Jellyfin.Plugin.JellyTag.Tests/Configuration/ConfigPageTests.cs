using System.Text.RegularExpressions;
using Jellyfin.Plugin.JellyTag.Configuration;

namespace Jellyfin.Plugin.JellyTag.Tests.Configuration;

// The config page builds its badge options and custom badges from GET JellyTag/Catalogue: a copy of
// the catalogue's lists in the page would drift from the keys the server applies (#75).
public class ConfigPageTests
{
    private static readonly string Page = ReadPage();

    private static string ReadPage()
    {
        var assembly = typeof(BadgeCatalogue).Assembly;
        var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith("configPage.html", StringComparison.Ordinal));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd();
    }

    public static TheoryData<string> CatalogueKeys()
    {
        var data = new TheoryData<string>();
        foreach (var key in BadgeCatalogue.Entries.SelectMany(e => new[] { e.Key, e.Option }).Append(BadgeCatalogue.DvProfileKey(string.Empty)).Distinct())
        {
            data.Add(key);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(CatalogueKeys))]
    public void Page_HoldsNoBadgeKey(string key)
    {
        Assert.DoesNotMatch(new Regex($"['\"]{Regex.Escape(key)}['\"]"), Page);
    }

    [Fact]
    public void Page_LoadsTheCatalogue()
    {
        Assert.Contains("'JellyTag/Catalogue'", Page, StringComparison.Ordinal);
    }
}
