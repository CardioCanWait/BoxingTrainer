using System.Globalization;
using Ccw.Boxing.BoxingTrainer.Domain.Execution;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Maui;
using Ccw.Boxing.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;
using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Foundation.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>The active workout screen's view model driving the real execution engine on a virtual clock: what it shows and what its buttons do.</summary>
[TestFixture]
public sealed class ActiveWorkoutViewModelTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);
    private ExecutionTestRig _rig = null!;
    private WorkoutLaunchService _launcher = null!;
    private ActiveWorkoutViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        AppResources.Culture = CultureInfo.InvariantCulture;
        _rig = new ExecutionTestRig();
        _launcher = new WorkoutLaunchService(new AppNavigationService());
        var coordinator = new ActiveWorkoutCoordinator(_rig.Engine, _rig.Control, _rig.Drills, _rig.Stop, _rig.Recovery);
        _sut = new ActiveWorkoutViewModel(coordinator, _launcher, new ActiveWorkoutTexts(), new WorkoutTexts(), Substitute.For<IAppLogger>(), _rig.Clock);
    }

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    private static WorkoutPlan TwoRoundPlan() => WorkoutPlanFixtures.Workout([
        WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.IndividualCommands, 10), WorkoutPlanFixtures.Drill("d2", DrillExecutionMode.IndividualCommands, 10)),
        WorkoutPlanFixtures.Round("r2", 10, 0, WorkoutPlanFixtures.Drill("d3", DrillExecutionMode.IndividualCommands, 10)),
    ]);

    private async Task<Task> StartAsync()
    {
        _launcher.Prepare(TwoRoundPlan());
        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(3));
        return load;
    }

    [Test]
    public async Task WithoutAPendingWorkout_ShowsTheNoWorkoutMessage()
    {
        await _sut.LoadCommand.ExecuteAsync(null);
        Assert.That(_sut.Headline, Is.EqualTo(AppResources.ActiveWorkoutNoWorkout));
        Assert.That(_sut.IsFinished, Is.False);
    }

    [Test]
    public async Task WhileTraining_ShowsRoundDrillCountdownComboAndPace()
    {
        var load = await StartAsync();

        Assert.That(_sut.Headline, Is.EqualTo("Round 1 of 2"));
        Assert.That(_sut.Detail, Is.EqualTo("Drill 1 of 2"));
        Assert.That(_sut.ClockText, Is.EqualTo("0:17").Or.EqualTo("0:18"), "round time left, counted down");
        Assert.That(_sut.ComboText, Is.Not.Empty);
        Assert.That(_sut.PaceText, Is.EqualTo("Pace 100%"));
        Assert.That(_sut.PaceTone, Is.EqualTo(PaceTone.Nominal));
        Assert.That(_sut.CanAdjustPace && _sut.CanSkip, Is.True);
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
    }

    [Test]
    public async Task PauseOrResume_TogglesThePausedState()
    {
        var load = await StartAsync();

        _sut.PauseOrResumeCommand.Execute(null);
        Assert.That(_sut.IsPaused, Is.True);
        Assert.That(_sut.Headline, Is.EqualTo("Paused"));
        Assert.That(_sut.Detail, Is.EqualTo("Round 1 of 2"));
        Assert.That(_sut.CanAdjustPace, Is.False);

        _sut.PauseOrResumeCommand.Execute(null);
        Assert.That(_sut.IsPaused, Is.False);
        Assert.That(_sut.Headline, Is.EqualTo("Round 1 of 2"));
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
    }

    [Test]
    public async Task FasterAndSlower_ChangeThePaceShown()
    {
        var load = await StartAsync();

        _sut.FasterCommand.Execute(null);
        Assert.That(_sut.PaceText, Is.EqualTo("Pace 125%"));
        Assert.That(_sut.PaceTone, Is.EqualTo(PaceTone.Faster));
        _sut.SlowerCommand.Execute(null);
        _sut.SlowerCommand.Execute(null);
        Assert.That(_sut.PaceText, Is.EqualTo("Pace 80%"));
        Assert.That(_sut.PaceTone, Is.EqualTo(PaceTone.Slower));
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
    }

    [Test]
    public async Task SkipDrill_MovesToTheNextDrill()
    {
        var load = await StartAsync();

        _sut.SkipDrillCommand.Execute(null);
        await _rig.Pump(TimeSpan.FromMilliseconds(500));

        Assert.That(_sut.Detail, Is.EqualTo("Drill 2 of 2"));
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
    }

    [Test]
    public async Task WhenTheWorkoutEnds_IsFinishedAndTheSummaryIsAvailable()
    {
        var load = await StartAsync();
        await _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);

        Assert.That(_sut.IsFinished, Is.True);
        Assert.That(_sut.Summary!.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
        Assert.That(_sut.Summary.HistoryEntryId, Is.Not.Null.And.Not.Empty);
        Assert.That(_sut.Headline, Is.EqualTo("Workout complete"));
    }
}
