using System.Globalization;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.UserPromptCoordination;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Checks that the warm-up explanation control follows the active warm-up and saved preference.</summary>
[TestFixture]
public sealed class ActiveWorkoutWarmUpExplanationTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);
    private ExecutionTestRig _rig = null!;
    private WorkoutLaunchService _launcher = null!;
    private IAppNavigationService _navigation = null!;
    private WarmUpExplanationService _warmUpExplanation = null!;
    private ActiveWorkoutViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        AppResources.Culture = CultureInfo.InvariantCulture;
        _warmUpExplanation = new WarmUpExplanationService(new InMemorySettings());
        _rig = ExecutionTestRig.WithWarmUpExplanation(explanation: _warmUpExplanation);
        _navigation = Substitute.For<IAppNavigationService>();
        _launcher = new WorkoutLaunchService(_navigation, new UserPreferencesService(new InMemoryUserPreferencesPort()), Substitute.For<IAppLogger>());
        var coordinator = new ActiveWorkoutCoordinator(_rig.Engine, _rig.Control, _rig.Recovery, new WorkoutCueStyleService(_rig.Registry), _rig.SettingsRefresh);
        _sut = new ActiveWorkoutViewModel(coordinator, new WorkoutHistoryService(_rig.History), _launcher, new ActiveWorkoutTexts(), new WorkoutTexts(), _navigation, Substitute.For<IAlertDisplay>(), Substitute.For<IAppLogger>(), _rig.Clock, _warmUpExplanation);
    }

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    [Test]
    public async Task Toggle_IsVisibleOnlyDuringWarmUp()
    {
        _launcher.Prepare(WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.CalledDrill("r1-d"))],
            warmUp: WorkoutPlanFixtures.Round("w", 20, 0, WorkoutPlanFixtures.CalledDrill("w-d"))));

        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(3));
        Assert.That((_sut.ShowWarmUpExplanation, _sut.WarmUpExplanationEnabled), Is.EqualTo((true, true)));

        _sut.SkipCommand.Execute(null);
        await _rig.Pump(TimeSpan.FromMilliseconds(500));

        Assert.That(_sut.ShowWarmUpExplanation, Is.False);
        await Finish(load);
    }

    [Test]
    public async Task ReturningFromTrainingSettings_ResyncsSavedPreferenceAndPersistsWarmUpChange()
    {
        _launcher.Prepare(WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.CalledDrill("r1-d"))],
            warmUp: WorkoutPlanFixtures.Round("w", 20, 0, WorkoutPlanFixtures.CalledDrill("w-d"))));

        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(3));
        await _sut.OpenSettingsCommand.ExecuteAsync(null);
        _warmUpExplanation.Handle(new SaveWarmUpExplanationCommand(false));
        _sut.ResumeAfterSettingsCommand.Execute(null);
        Assert.That(_sut.WarmUpExplanationEnabled, Is.False);

        _sut.WarmUpExplanationEnabled = true;

        Assert.That(_warmUpExplanation.Handle(new GetWarmUpExplanationQuery()), Is.True);
        await Finish(load);
    }

    private Task<int> Finish(Task load) => _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
}
