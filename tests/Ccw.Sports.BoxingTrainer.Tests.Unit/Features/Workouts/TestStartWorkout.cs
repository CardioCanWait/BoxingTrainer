using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using NSubstitute;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>Builds the real hand-off services behind the start buttons over empty in-memory preferences, so screen tests only name what they watch.</summary>
internal static class TestStartWorkout
{
    public static (WorkoutLaunchService Launcher, StartWorkoutSheetService Sheet) Create(IAppNavigationService navigation, bool includeWarmUp = true, bool includeCoolDown = true)
    {
        var preferences = new UserPreferencesService(new InMemoryUserPreferencesPort
        {
            Stored = UserPreferences.Default.WithOptionalBlocks(includeWarmUp, includeCoolDown),
        });
        var logger = Substitute.For<IAppLogger>();
        var launcher = new WorkoutLaunchService(navigation, preferences, logger);
        var sheet = new StartWorkoutSheetService(navigation, launcher, preferences, new WorkoutTexts(), logger);
        return (launcher, sheet);
    }

    public static bool HasDifferentWarmUpAtDefaultDraw(WorkoutPlan plan) =>
        PureCalmBlocks.Apply(plan, [], draw: 0).WarmUp != plan.WarmUp;

    public static WorkoutPlan SavedPlanWithChangedWarmUpDraw() =>
        PureCalmBlocks.Apply(WorkoutPlanFixtures.Workout(
            warmUp: WorkoutPlanFixtures.Round("warmup", 120, 20, WorkoutPlanFixtures.CalledDrill("warmup-drill")),
            coolDown: WorkoutPlanFixtures.Round("cooldown", 120, 0, WorkoutPlanFixtures.CalledDrill("cooldown-drill"))), [], draw: 1);
}
