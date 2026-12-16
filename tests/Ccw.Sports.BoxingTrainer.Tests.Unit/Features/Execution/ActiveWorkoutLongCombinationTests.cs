using System.Globalization;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.UserPromptCoordination;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Checks that long combination names receive the active workout's compact display layout.</summary>
[TestFixture]
public sealed class ActiveWorkoutLongCombinationTests
{
    private ExecutionTestRig _rig = null!;
    private WorkoutLaunchService _launcher = null!;
    private ActiveWorkoutViewModel _viewModel = null!;

    [SetUp]
    public void SetUp()
    {
        AppResources.Culture = CultureInfo.InvariantCulture;
        _rig = ExecutionTestRig.WithWarmUpExplanation();
        var navigation = Substitute.For<IAppNavigationService>();
        _launcher = new WorkoutLaunchService(navigation, new UserPreferencesService(new InMemoryUserPreferencesPort()), Substitute.For<IAppLogger>());
        var coordinator = new ActiveWorkoutCoordinator(_rig.Engine, _rig.Control, _rig.Recovery, new WorkoutCueStyleService(_rig.Registry), _rig.SettingsRefresh);
        _viewModel = new ActiveWorkoutViewModel(coordinator, new WorkoutHistoryService(_rig.History), _launcher, new ActiveWorkoutTexts(), new WorkoutTexts(), navigation, Substitute.For<IAlertDisplay>(), Substitute.For<IAppLogger>(), _rig.Clock);
    }

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    [TestCase(2, false)]
    [TestCase(8, true)]
    public async Task AWorkoutWithAVeryLongCombination_MakesRoomForItFromTheStart(int moves, bool expected)
    {
        var longDrill = new DrillPlan("d2", WorkoutObjective.Technique, DrillExecutionMode.Conditioning,
            Enumerable.Repeat(WorkoutPlanFixtures.RearLowKick(), moves), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(2));
        _launcher.Prepare(WorkoutPlanFixtures.Workout([
            WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.Conditioning, 10), longDrill),
        ]));

        var load = _viewModel.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(1));

        Assert.That(_viewModel.HasLongCombos, Is.EqualTo(expected));
        Assert.That(_viewModel.UsesCompactRing, Is.EqualTo(expected), "only very long combinations make it compact");
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), TimeSpan.FromMinutes(5));
    }
}
