using Ccw.Sports.BoxingTrainer.Maui.Features.Survey.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Survey.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Survey;

/// <summary>Registers the post-workout survey (page and view model).</summary>
public static class SurveyServiceCollectionExtensions
{
    /// <summary>Adds the survey page and its view model.</summary>
    public static IServiceCollection AddSurveyUi(this IServiceCollection services)
    {
        services.AddTransient<WorkoutSurveyViewModel>();
        services.AddTransient<WorkoutSurveyPage>();
        return services;
    }
}
