using Ccw.Sports.BoxingTrainer.Maui.Features.About.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.About.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Summary.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Summary.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Favorites.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Favorites.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.History.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.History.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Home.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Home.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Survey.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Survey.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Widgets;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.About;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Onboarding;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Privacy;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Maui.Composition;

/// <summary>
/// Registers the head's presentation: the workout screens (home, Workouts, favorites, history, customization, the workout destination and the post-workout survey),
/// training settings, the first-start setup tour, About &amp; Privacy, widgets and privacy with the UI services they share. Each screen is a transient page plus its transient view model, listed here in one place; widgets keep their own
/// registration because they also register the platform description. One entry point keeps <see cref="MauiProgram"/> within its class coupling limit as screens are added.
/// </summary>
public static class PresentationServiceCollectionExtensions
{
    /// <summary>Adds every workout screen with its view model and the shared workout UI services.</summary>
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddWorkoutUiServices();
        services.AddScreen<HomePage, HomeViewModel>();
        services.AddScreen<CatalogPage, CatalogViewModel>();
        services.AddScreen<FavoritesPage, FavoritesViewModel>();
        services.AddScreen<HistoryPage, HistoryViewModel>();
        services.AddScreen<CustomizePage, CustomizeViewModel>();
        services.AddScreen<WorkoutSummaryPage, WorkoutSummaryViewModel>();
        services.AddScreen<ActiveWorkoutPage, ActiveWorkoutViewModel>();
        services.AddScreen<WorkoutSurveyPage, WorkoutSurveyViewModel>();
        services.AddWidgetsFeature();
        services.AddTransient<SportChoiceViewModel>();
        services.AddTransient<StanceChoiceViewModel>();
        services.AddTransient<WarmUpExplanationViewModel>();
        services.AddTransient<CommandSpacingViewModel>();
        services.AddTransient<VoiceSpeedViewModel>();
        services.AddTransient<PerformanceTimeViewModel>();
        services.AddTransient<CoachSetupViewModel>();
        services.AddTransient<CombinationCueOptionsViewModel>();
        services.AddScreen<TrainingSettingsPage, TrainingSettingsViewModel>();
        services.AddSingleton<OnboardingService>();
        services.AddScreen<OnboardingPage, OnboardingViewModel>();
        services.AddSingleton<AboutService>();
        services.AddScreen<AboutPrivacyPage, AboutPrivacyViewModel>();
        services.AddPrivacy();
        return services;
    }

    private static void AddScreen<TPage, TViewModel>(this IServiceCollection services)
        where TPage : class
        where TViewModel : class
    {
        services.AddTransient<TViewModel>();
        services.AddTransient<TPage>();
    }
}
