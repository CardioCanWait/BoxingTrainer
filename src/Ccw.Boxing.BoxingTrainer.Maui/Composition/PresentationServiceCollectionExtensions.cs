using Ccw.Boxing.BoxingTrainer.Maui.Features.ActiveWorkout;
using Ccw.Boxing.BoxingTrainer.Maui.Features.Catalog;
using Ccw.Boxing.BoxingTrainer.Maui.Features.Curated;
using Ccw.Boxing.BoxingTrainer.Maui.Features.Customize;
using Ccw.Boxing.BoxingTrainer.Maui.Features.Favorites;
using Ccw.Boxing.BoxingTrainer.Maui.Features.History;
using Ccw.Boxing.BoxingTrainer.Maui.Features.Home;
using Ccw.Boxing.BoxingTrainer.Maui.Features.Survey;
using Ccw.Boxing.BoxingTrainer.Maui.Features.Widgets;
using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Boxing.BoxingTrainer.Maui.Composition;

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
        services.AddPrivacy();
        return services;
    }
}
