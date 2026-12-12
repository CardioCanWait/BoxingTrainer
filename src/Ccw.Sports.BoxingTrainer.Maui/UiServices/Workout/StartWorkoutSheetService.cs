using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// The single entry point every list and card calls when a workout is tapped: it opens the shared "Start Workout" pop-up (warm-up and cool-down switches, Start,
/// Customize, See Summary) through <see cref="IAppNavigationService"/>. Fresh workouts use the current warm-up draw; saved favorites preserve their exact snapshot
/// and show optional-block switches from that snapshot. Keeping the call here means
/// no list knows how the pop-up looks or what its buttons do, so all of them behave identically.
/// </summary>
public sealed class StartWorkoutSheetService(
    IAppNavigationService navigation,
    WorkoutLaunchService launcher,
    UserPreferencesService preferences,
    WorkoutTexts texts,
    IAppLogger logger)
{
    private const string LogCategory = "StartWorkoutSheet";

    /// <summary>Opens the pop-up for a workout.</summary>
    /// <param name="title">The localized workout title shown at the top.</param>
    /// <param name="subtitle">The localized summary line shown under the title.</param>
    /// <param name="plan">The workout the actions work on.</param>
    public Task ShowAsync(string title, string subtitle, WorkoutPlan plan)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(subtitle);
        ArgumentNullException.ThrowIfNull(plan);
        return OpenAsync(title, subtitle, plan, preservePlan: false);
    }

    /// <summary>Opens a saved favorite without regenerating its plan; the switches reflect the saved optional blocks.</summary>
    public Task ShowSavedAsync(string title, string subtitle, WorkoutPlan plan)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(subtitle);
        ArgumentNullException.ThrowIfNull(plan);
        return OpenAsync(title, subtitle, plan, preservePlan: true);
    }

    private async Task OpenAsync(string title, string subtitle, WorkoutPlan plan, bool preservePlan)
    {
        var choice = UserPreferences.Default;
        try
        {
            choice = await preferences.Handle(new GetUserPreferencesQuery()).ConfigureAwait(true);
        }
        catch (UserDataStoreException exception)
        {
            logger.Error(LogCategory, "The warm-up and cool-down choice could not be read.", exception);
        }

        if (preservePlan)
        {
            choice = choice.WithOptionalBlocks(plan.WarmUp is not null, plan.CoolDown is not null);
        }
        else
        {
            // Fresh workouts use the current warm-up draw; stored workouts may still carry a fighting cool-down.
            var stored = plan;
            plan = launcher.WithCurrentWarmUp(stored, choice.ExcludedTechniqueIds);
            if (!ReferenceEquals(plan, stored))
            {
                // The caller summarised the replacement without the user's exclusions, which can shorten it.
                subtitle = subtitle == texts.Summary(stored) ? texts.Summary(plan)
                    : subtitle == texts.SportSummary(stored) ? texts.SportSummary(plan)
                    : subtitle;
            }
        }

        var closer = new PopupCloser();
        var sheet = new StartWorkoutSheetViewModel(title, subtitle, plan, choice, launcher, navigation, preferences, texts, closer, logger);
        await navigation.ShowStartWorkoutSheetAsync(sheet, closer).ConfigureAwait(true);
    }
}
