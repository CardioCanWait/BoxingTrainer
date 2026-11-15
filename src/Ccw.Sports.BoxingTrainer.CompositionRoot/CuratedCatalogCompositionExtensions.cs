using Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.CuratedCatalog.Infrastructure;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;

namespace Ccw.Sports.BoxingTrainer.CompositionRoot;

/// <summary>
/// Wires the curated workout catalog: the HTTP source adapter over one long-lived HttpClient without automatic redirects (base address
/// <see cref="HttpCuratedCatalogSourceAdapter.DefaultBaseAddress"/>, <see cref="RequestTimeout"/> per request), the file cache adapter under the app data folder, and the singleton <see cref="CuratedCatalogService"/> that serializes syncs.
/// </summary>
public static class CuratedCatalogCompositionExtensions
{
    /// <summary>Upper bound for one catalog or workout download; a slower connection is treated as offline.</summary>
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Folder (inside the app data directory) that holds the offline copy of the curated workouts.</summary>
    public const string CacheFolderName = "curated-workouts";

    /// <summary>
    /// Registers the curated catalog feature. The cache lives in <see cref="CacheFolderName"/> under the platform's persistent app data directory,
    /// resolved when the cache adapter is first created (not at registration), so the plain net10.0 architecture-test leg never touches the platform API.
    /// </summary>
    public static IServiceCollection AddCuratedCatalog(this IServiceCollection services)
    {
        services.TryAddSingleton<ICuratedCatalogSourcePort>(sp => new HttpCuratedCatalogSourceAdapter(
            new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = HttpCuratedCatalogSourceAdapter.DefaultBaseAddress, Timeout = RequestTimeout },
            sp.GetRequiredService<ILogger<HttpCuratedCatalogSourceAdapter>>()));
        services.TryAddSingleton<ICuratedWorkoutCachePort>(sp => new FileCuratedWorkoutCacheAdapter(
            Path.Combine(FileSystem.AppDataDirectory, CacheFolderName),
            sp.GetRequiredService<ILogger<FileCuratedWorkoutCacheAdapter>>()));
        services.TryAddSingleton<CuratedCatalogService>();
        return services;
    }
}
