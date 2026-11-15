using Ccw.Sports.BoxingTrainer.Maui.Features.About;
using Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout;
using Ccw.Sports.BoxingTrainer.Maui.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Maui.Features.Curated;
using Ccw.Sports.BoxingTrainer.Maui.Features.Customize;
using Ccw.Sports.BoxingTrainer.Maui.Features.Favorites;
using Ccw.Sports.BoxingTrainer.Maui.Features.History;
using Ccw.Sports.BoxingTrainer.Maui.Features.Home;
using Ccw.Sports.BoxingTrainer.Maui.Features.Survey;
using Ccw.Sports.BoxingTrainer.Maui.Features.Widgets;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Maui.Composition;

/// <summary>
/// Registers the head's presentation: the workout screens (home, template catalog, curated, favorites, history, customization and the workout destination), widgets and privacy with
/// the UI services they share. One entry point keeps <see cref="MauiProgram"/> within its class coupling limit as screens are added.
/// </summary>
public static class PresentationServiceCollectionExtensions
{
    /// <summary>Adds every workout screen with its view model and the shared workout UI services.</summary>
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddWorkoutUiServices();
        services.AddHomeUi();
        services.AddCatalogUi();
        services.AddCuratedUi();
        services.AddFavoritesUi();
        services.AddHistoryUi();
        services.AddCustomizeUi();
        services.AddActiveWorkoutUi();
        services.AddSurveyUi();
        services.AddWidgetsFeature();
        services.AddAboutUi();
        services.AddPrivacy();
        return services;
    }
}
