using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>Registers the workout UI services shared by every list and card: localized workout texts and the one-tap launch hand-off.</summary>
public static class WorkoutUiServiceCollectionExtensions
{
    /// <summary>Adds <see cref="WorkoutTexts"/> and <see cref="WorkoutLaunchService"/>.</summary>
    public static IServiceCollection AddWorkoutUiServices(this IServiceCollection services)
    {
        services.AddSingleton<WorkoutTexts>();
        services.AddSingleton<WorkoutLaunchService>();
        return services;
    }
}
