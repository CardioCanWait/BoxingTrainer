using System.Globalization;
using Ccw.Foundation.Abstractions;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.UserPromptCoordination;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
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
    private const string ManualOnlyCategory = "ManualOnly";
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);
    private ExecutionTestRig _rig = null!;
    private WorkoutLaunchService _launcher = null!;
    private IAppNavigationService _navigation = null!;
    private WarmUpExplanationService? _warmUpExplanation;
    private IAppLogger _logger = null!;
    private ActiveWorkoutViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        AppResources.Culture = CultureInfo.InvariantCulture;
        _warmUpExplanation = new WarmUpExplanationService(new InMemorySettings());
        _logger = Substitute.For<IAppLogger>();
        BuildHost(_warmUpExplanation);
    }

    private void BuildHost(WarmUpExplanationService? explanation)
    {
        _warmUpExplanation = explanation;
        _rig = ExecutionTestRig.WithWarmUpExplanation(explanation: explanation);
        _navigation = Substitute.For<IAppNavigationService>();
        _launcher = new WorkoutLaunchService(_navigation, new UserPreferencesService(new InMemoryUserPreferencesPort()), _logger);
        var coordinator = new ActiveWorkoutCoordinator(_rig.Engine, _rig.Control, _rig.Recovery, new WorkoutCueStyleService(_rig.Registry), _rig.SettingsRefresh);
        _sut = new ActiveWorkoutViewModel(coordinator, new WorkoutHistoryService(_rig.History), _launcher, new ActiveWorkoutTexts(), new WorkoutTexts(), _navigation, Substitute.For<IAlertDisplay>(), _logger, _rig.Clock, explanation);
    }

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    [Test]
    public async Task Toggle_IsVisibleOnlyDuringWarmUp()
    {
        _launcher.Prepare(WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.CalledDrill("r1-d"))],
            warmUp: WorkoutPlanFixtures.Round("w", 20, 0, WorkoutPlanFixtures.CalledDrill("w-d"))));

        Assert.That(_sut.CanOpenSettings, Is.False, "settings remain hidden until the run starts");
        await _sut.OpenSettingsCommand.ExecuteAsync(null);
        _ = _navigation.DidNotReceive().NavigateToTrainingSettingsAsync();
        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(3));
        Assert.That((_sut.ShowWarmUpExplanation, _sut.WarmUpExplanationEnabled, _sut.CanOpenSettings), Is.EqualTo((true, true, true)));

        _sut.SkipCommand.Execute(null);
        await _rig.Pump(TimeSpan.FromMilliseconds(500));

        Assert.That(_sut.ShowWarmUpExplanation, Is.False);
        await Finish(load);
        Assert.That(_sut.CanOpenSettings, Is.True, "settings remain available after the workout ends");
        await _sut.OpenSettingsCommand.ExecuteAsync(null);
        await _navigation.Received(1).NavigateToTrainingSettingsAsync();
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task Toggle_IsHiddenWhenWarmUpPreferenceServiceIsUnavailable()
    {
        BuildHost(null);
        _launcher.Prepare(WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.CalledDrill("r1-d"))],
            warmUp: WorkoutPlanFixtures.Round("w", 20, 0, WorkoutPlanFixtures.CalledDrill("w-d"))));

        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(3));

        Assert.That(_sut.ShowWarmUpExplanation, Is.False);
        await Finish(load);
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task ReturningFromTrainingSettings_ResyncsSavedPreferenceAndPersistsWarmUpChange()
    {
        _launcher.Prepare(WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.CalledDrill("r1-d"))],
            warmUp: WorkoutPlanFixtures.Round("w", 20, 0, WorkoutPlanFixtures.CalledDrill("w-d"))));

        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(3));
        await _sut.OpenSettingsCommand.ExecuteAsync(null);
        _warmUpExplanation!.Handle(new SaveWarmUpExplanationCommand(false));
        _sut.ResumeAfterSettingsCommand.Execute(null);
        Assert.That(_sut.WarmUpExplanationEnabled, Is.False);

        _sut.WarmUpExplanationEnabled = true;

        Assert.That(_warmUpExplanation!.Handle(new GetWarmUpExplanationQuery()), Is.True);
        await Finish(load);
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task PausingDuringThePostWarmUpRest_DoesNotShowTheWarmUpToggleAgain()
    {
        _launcher.Prepare(WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.CalledDrill("r1-d"))],
            warmUp: WorkoutPlanFixtures.Round("w", 20, 20, WorkoutPlanFixtures.CalledDrill("w-d"))));

        var load = _sut.LoadCommand.ExecuteAsync(null);
        for (var i = 0; i < 500 && !(_rig.Engine.Snapshot is { State: WorkoutExecutionState.Resting, BlockKind: WorkoutBlockKind.WarmUp }); i++)
        {
            await _rig.Pump(TimeSpan.FromMilliseconds(50));
        }

        Assert.That(_rig.Engine.Snapshot?.State, Is.EqualTo(WorkoutExecutionState.Resting));
        Assert.That(_rig.Control.Handle(new PauseWorkoutCommand()), Is.True);
        Assert.That(_rig.Engine.Snapshot?.PausedFrom, Is.EqualTo(WorkoutExecutionState.Resting));
        Assert.That(_sut.ShowWarmUpExplanation, Is.False);

        _rig.Control.Handle(new ResumeWorkoutCommand());
        await Finish(load);
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task FailedWarmUpPreferenceSave_RevertsTheSwitchWithoutCrashing()
    {
        var settings = Substitute.For<ISettings>();
        settings.GetBool(Arg.Any<string>(), Arg.Any<bool>()).Returns(true);
        settings.When(s => s.SetBool(Arg.Any<string>(), Arg.Any<bool>())).Do(_ => throw new InvalidOperationException("store down"));
        BuildHost(new WarmUpExplanationService(settings));
        _launcher.Prepare(WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.CalledDrill("r1-d"))],
            warmUp: WorkoutPlanFixtures.Round("w", 20, 0, WorkoutPlanFixtures.CalledDrill("w-d"))));

        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(3));
        _sut.WarmUpExplanationEnabled = false;

        Assert.That(_sut.WarmUpExplanationEnabled, Is.True);
        _logger.Received().Error("ActiveWorkout", "Saving the warm-up explanation choice failed.", Arg.Any<Exception>(), Arg.Any<string>(), Arg.Any<string>());
        await Finish(load);
    }

    private Task<int> Finish(Task load) => _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
}
