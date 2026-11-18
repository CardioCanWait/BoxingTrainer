using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>Registers the workout UI services shared by every list and card: localized workout texts, the one-tap launch hand-off and the active workout screen's texts and engine coordinator.</summary>
public static class WorkoutUiServiceCollectionExtensions
{
    /// <summary>Adds <see cref="WorkoutTexts"/>, <see cref="WorkoutLaunchService"/> and the workout summary texts and launcher and the customize launcher.</summary>
    public static IServiceCollection AddWorkoutUiServices(this IServiceCollection services)
    {
        services.AddSingleton<WorkoutTexts>();
        services.AddSingleton<WorkoutLaunchService>();
        services.AddSingleton<WorkoutSummaryTexts>();
        services.AddSingleton<WorkoutSummaryLauncher>();
        services.AddSingleton<WorkoutCustomizeLauncher>();
        services.AddSingleton<ActiveWorkoutTexts>();
        services.AddSingleton<ActiveWorkoutCoordinator>();
        return services;
    }
}
