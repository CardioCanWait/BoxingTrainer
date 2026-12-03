using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// The single hand-off from every "start" button (home card, templates, curated, favorites, history, customization) to the workout screen: it gives the workout the warm-up of the current
/// draw and replaces a fighting cool-down (<see cref="PureCalmBlocks"/>), leaves out the warm-up
/// or cool-down the user switched off, remembers the plan to run and navigates to the active-workout destination, which reads <see cref="Pending"/> when it opens.
/// When the saved choice cannot be read the workout runs whole. Keeping the hand-off here means no list or card knows how the workout screen works, so that
/// screen can change without touching them.
/// </summary>
public sealed class WorkoutLaunchService(IAppNavigationService navigation, UserPreferencesService preferences, IAppLogger logger, WarmUpDrawService? warmUpDraw = null)
{
    private const string LogCategory = "WorkoutLaunch";

    /// <summary>The plan that the workout screen should run next, or <see langword="null"/> before any start.</summary>
    public WorkoutPlan? Pending { get; private set; }

    /// <summary>
    /// The plan as it would be started now: with the warm-up of the current draw and any fighting cool-down replaced (<see cref="PureCalmBlocks"/>).
    /// </summary>
    public WorkoutPlan WithCurrentWarmUp(WorkoutPlan plan, IEnumerable<string> excludedTechniqueIds) =>
        PureCalmBlocks.Apply(plan, excludedTechniqueIds, warmUpDraw?.Handle(new GetWarmUpDrawQuery()) ?? 0);

    /// <summary>Remembers the plan as it is as the one to run next, without opening anything (the screen that is already open picks it up).</summary>
    public void Prepare(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        Pending = plan;
    }

    /// <summary>
    /// Opens the workout screen with the optional blocks chosen right now, whether or not that choice could be saved: what the user sees switched off is left out.
    /// </summary>
    public Task StartAsync(WorkoutPlan plan, bool includeWarmUp, bool includeCoolDown)
    {
        ArgumentNullException.ThrowIfNull(plan);
        Prepare(PureOptionalBlocks.Apply(plan, includeWarmUp, includeCoolDown));
        return navigation.NavigateToActiveWorkoutAsync();
    }

    /// <summary>Remembers the plan with the saved choice of optional blocks and opens the workout screen.</summary>
    public async Task StartAsync(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        try
        {
            var choice = await preferences.Handle(new GetUserPreferencesQuery()).ConfigureAwait(true);
            // The home screen starts a recommendation directly, which may be a stored workout with an old warm-up or cool-down.
            Prepare(PureOptionalBlocks.Apply(WithCurrentWarmUp(plan, choice.ExcludedTechniqueIds), choice.IncludeWarmUp, choice.IncludeCoolDown));
        }
        catch (UserDataStoreException exception)
        {
            logger.Error(LogCategory, "The warm-up and cool-down choice could not be read; the workout runs whole.", exception);
            Prepare(WithCurrentWarmUp(plan, []));
        }

        await navigation.NavigateToActiveWorkoutAsync().ConfigureAwait(true);
    }
}
