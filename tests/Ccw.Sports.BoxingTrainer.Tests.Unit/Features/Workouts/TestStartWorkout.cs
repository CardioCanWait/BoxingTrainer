using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.CuratedCatalog;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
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
        var sheet = CreateSheet(navigation, launcher, preferences, new WorkoutTexts(), logger);
        return (launcher, sheet);
    }

    public static StartWorkoutSheetService CreateSheet(IAppNavigationService navigation, WorkoutLaunchService launcher, UserPreferencesService preferences, WorkoutTexts texts, IAppLogger logger)
    {
        var catalog = new WorkoutCatalogService(preferences, new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()), AdaptationFixtures.Service());
        var curated = new CuratedCatalogService(new FakeCatalogSource { Online = false }, new InMemoryCuratedCache());
        return new StartWorkoutSheetService(navigation, launcher, preferences, texts, logger, curated, catalog);
    }

    public static bool HasDifferentWarmUpAtDefaultDraw(WorkoutPlan plan) =>
        PureCalmBlocks.Apply(plan, [], draw: 0).WarmUp != plan.WarmUp;

    public static WorkoutPlan SavedPlanWithChangedWarmUpDraw() =>
        PureCalmBlocks.Apply(WorkoutPlanFixtures.Workout(
            warmUp: WorkoutPlanFixtures.Round("warmup", 120, 20, WorkoutPlanFixtures.CalledDrill("warmup-drill")),
            coolDown: WorkoutPlanFixtures.Round("cooldown", 120, 0, WorkoutPlanFixtures.CalledDrill("cooldown-drill"))), [], draw: 1);
}
