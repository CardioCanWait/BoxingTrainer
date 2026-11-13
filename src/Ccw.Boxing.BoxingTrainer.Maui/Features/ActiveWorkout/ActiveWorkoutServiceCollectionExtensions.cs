using Ccw.Boxing.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;
using Ccw.Boxing.BoxingTrainer.Maui.Features.ActiveWorkout.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.ActiveWorkout;

/// <summary>Registers the interim workout destination (page and view model) that every workout start navigates to.</summary>
public static class ActiveWorkoutServiceCollectionExtensions
{
    /// <summary>Adds the workout destination page and its view model.</summary>
    public static IServiceCollection AddActiveWorkoutUi(this IServiceCollection services)
    {
        services.AddTransient<ActiveWorkoutViewModel>();
        services.AddTransient<ActiveWorkoutPage>();
        return services;
    }
}
