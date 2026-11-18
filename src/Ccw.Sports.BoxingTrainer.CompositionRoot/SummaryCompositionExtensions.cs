using Ccw.Sports.BoxingTrainer.Application.Features.Summary.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ccw.Sports.BoxingTrainer.CompositionRoot;

/// <summary>Wires the workout summary service. It has no dependencies, so it works on every head.</summary>
public static class SummaryCompositionExtensions
{
    /// <summary>Registers <see cref="WorkoutSummaryService"/>; TryAdd keeps any earlier registration in place.</summary>
    public static IServiceCollection AddSummaryFeature(this IServiceCollection services)
    {
        services.TryAddSingleton<WorkoutSummaryService>();
        return services;
    }
}
