using Ccw.Boxing.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Boxing.BoxingTrainer.Application.Features.Customization.Services;
using Ccw.Boxing.BoxingTrainer.Application.Features.Home.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ccw.Boxing.BoxingTrainer.CompositionRoot;

/// <summary>
/// Wires the presentation-facing services of the home screen, template catalog and workout customization. They only combine already registered services
/// (preferences, recommendations, planning) and the system clock, so they work on every head.
/// </summary>
public static class HomeCompositionExtensions
{
    /// <summary>Registers the home, catalog and customization services; TryAdd keeps any earlier registration in place.</summary>
    public static IServiceCollection AddHomeFeature(this IServiceCollection services)
    {
        services.TryAddSingleton<HomeService>();
        services.TryAddSingleton<WorkoutCatalogService>();
        services.TryAddSingleton<CustomWorkoutService>();
        return services;
    }
}
