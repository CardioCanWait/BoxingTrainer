using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>Registers the workout UI services shared by every list and card: localized workout texts, the one-tap launch hand-off and the active workout screen's texts and engine coordinator.</summary>
public static class WorkoutUiServiceCollectionExtensions
{
    /// <summary>Adds <see cref="WorkoutTexts"/> and <see cref="WorkoutLaunchService"/>.</summary>
    public static IServiceCollection AddWorkoutUiServices(this IServiceCollection services)
    {
        services.AddSingleton<WorkoutTexts>();
        services.AddSingleton<WorkoutLaunchService>();
        services.AddSingleton<ActiveWorkoutTexts>();
        services.AddSingleton<ActiveWorkoutCoordinator>();
        services.AddSingleton<WorkoutSurveyTexts>();
        services.AddSingleton<WorkoutSurveyLauncher>();
        return services;
    }
}
