using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Customization.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Home.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ccw.Sports.BoxingTrainer.CompositionRoot;

/// <summary>
/// Wires the presentation-facing services of the home screen, template catalog, curated list and workout customization. They combine registered catalog, preference,
/// recommendation, planning and clock services, so they work on every head.
/// </summary>
public static class HomeCompositionExtensions
{
    /// <summary>Registers the home, catalog and customization services; TryAdd keeps any earlier registration in place.</summary>
    public static IServiceCollection AddHomeFeature(this IServiceCollection services)
    {
        services.TryAddSingleton<HomeService>();
        services.TryAddSingleton<DailyHomeWorkoutProposalService>();
        services.TryAddSingleton<WorkoutCatalogService>();
        services.TryAddSingleton<CustomWorkoutService>();
        services.TryAddSingleton<CuratedBrowseService>();
        return services;
    }
}
