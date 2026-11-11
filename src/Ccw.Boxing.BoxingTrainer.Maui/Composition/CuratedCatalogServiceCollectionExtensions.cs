using Ccw.Boxing.BoxingTrainer.CompositionRoot;
using Ccw.Boxing.BoxingTrainer.Maui.UiServices.CuratedCatalog;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Boxing.BoxingTrainer.Maui.Composition;

/// <summary>
/// Head-side registration of the curated workout catalog: the shared wiring from the composition root plus the launch-time background sync that <see cref="App"/> starts. Kept out of <see cref="MauiProgram"/> to keep that
/// method's class coupling below the analyzer limit.
/// </summary>
internal static class CuratedCatalogServiceCollectionExtensions
{
    /// <summary>Registers the catalog services and <see cref="CuratedCatalogLaunchSync"/>.</summary>
    public static IServiceCollection AddCuratedCatalogFeature(this IServiceCollection services)
    {
        services.AddCuratedCatalog();
        services.AddSingleton<CuratedCatalogLaunchSync>();
        return services;
    }
}
