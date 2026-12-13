using Jellyfin.Plugin.JellyTag.Middleware;
using Jellyfin.Plugin.JellyTag.Services;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellyTag;

/// <summary>
/// Registers plugin services with Jellyfin.
/// </summary>
public class PluginServiceRegistrator : IPluginServiceRegistrator
{
    /// <inheritdoc />
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddSingleton(services =>
            new BadgeImages(
                BadgeImages.CustomFolderIn(Plugin.DataFolderIn(services.GetRequiredService<IApplicationPaths>())),
                services.GetRequiredService<ILogger<BadgeImages>>()));
        serviceCollection.AddSingleton<IQualityDetectionService, QualityDetectionService>();
        serviceCollection.AddSingleton<IImageOverlayService, ImageOverlayService>();
        serviceCollection.AddSingleton<IImageCacheService, ImageCacheService>();

        // Register middleware via IStartupFilter to intercept image requests for ALL clients
        serviceCollection.AddSingleton<IStartupFilter, JellyTagStartupFilter>();
    }
}
