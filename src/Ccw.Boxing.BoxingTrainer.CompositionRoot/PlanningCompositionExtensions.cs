using Ccw.Boxing.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Boxing.BoxingTrainer.Domain.Planning;
using Ccw.Boxing.BoxingTrainer.Domain.Validation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ccw.Boxing.BoxingTrainer.CompositionRoot;

/// <summary>
/// Wires the workout planning feature: the stateless <see cref="WorkoutPlanner"/> and <see cref="WorkoutValidator"/> over the default technique catalog
/// and duration caps, and the <see cref="WorkoutPlanningService"/> that plans, validates and scores workouts. Needs no ports, so it works on every head.
/// </summary>
public static class PlanningCompositionExtensions
{
    /// <summary>Registers the planning feature; TryAdd keeps any earlier registration (for example a test double) in place.</summary>
    public static IServiceCollection AddWorkoutPlanningFeature(this IServiceCollection services)
    {
        services.TryAddSingleton(_ => new WorkoutPlanner());
        services.TryAddSingleton(_ => new WorkoutValidator());
        services.TryAddSingleton<WorkoutPlanningService>();
        return services;
    }
}
