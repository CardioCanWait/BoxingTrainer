using System.Globalization;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.UserPromptCoordination;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.History.Services;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Verifies checkpoint recovery keeps provisional workout history consistent and records abandoned sessions.</summary>
[TestFixture]
public sealed class WorkoutRecoveryHistoryTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);
    private static readonly WorkoutPlan Plan = WorkoutPlanFixtures.Workout([
        WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.Conditioning, 10), WorkoutPlanFixtures.Drill("d2", DrillExecutionMode.Conditioning, 10)),
        WorkoutPlanFixtures.Round("r2", 10, 0, WorkoutPlanFixtures.Drill("d3", DrillExecutionMode.Conditioning, 10)),
    ]);
    private ExecutionTestRig _rig = null!;
    private WorkoutLaunchService _launcher = null!;
    private IAppNavigationService _navigation = null!;
    private IAlertDisplay _alerts = null!;
    private ActiveWorkoutViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        AppResources.Culture = CultureInfo.InvariantCulture;
        _rig = new ExecutionTestRig();
        _navigation = Substitute.For<IAppNavigationService>();
        _launcher = new WorkoutLaunchService(_navigation,
            new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(
                new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()),
            Substitute.For<IAppLogger>());
        var coordinator = new ActiveWorkoutCoordinator(_rig.Engine, _rig.Control, _rig.Recovery,
            new WorkoutCueStyleService(_rig.Registry));
        _alerts = Substitute.For<IAlertDisplay>();
        _sut = new ActiveWorkoutViewModel(coordinator, new WorkoutHistoryService(_rig.History), _launcher,
            new ActiveWorkoutTexts(), new WorkoutTexts(), _navigation, _alerts, Substitute.For<IAppLogger>(), _rig.Clock);
    }

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    [Test]
    public async Task StartingWithNoCheckpoint_FinalizesOrphanedProvisionalHistory()
    {
        var orphanPlan = WorkoutPlanFixtures.Workout();
        var orphan = new WorkoutHistoryEntry("orphan", _rig.Clock.GetUtcNow(), orphanPlan.Sport, orphanPlan.Objective,
            TimeSpan.FromMilliseconds(1), WorkoutCompletionStatus.EndedEarly,
            workoutPlanId: orphanPlan.Id, plan: orphanPlan, isFinalized: false);
        await _rig.History.AppendAsync(orphan);
        _launcher.Prepare(Plan);

        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(3));
        var rows = await new WorkoutHistoryService(_rig.History).Handle(new GetWorkoutHistoryQuery());

        Assert.That(rows.Single(entry => entry.Id == orphan.Id).IsFinalized, Is.True);
        await FinishAsync(load);
    }

    [Test]
    public async Task DecliningRecovery_FinalizesHistoryAtCheckpointTimestamp()
    {
        using var cts = new CancellationTokenSource();
        var interrupted = _rig.Engine.Handle(new StartWorkoutCommand(Plan), cts.Token);
        await _rig.Pump(TimeSpan.FromSeconds(3));
        await cts.CancelAsync();
        await _rig.PumpUntilDone(interrupted, Limit);
        var checkpoint = await _rig.Recovery.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Execution.Queries.GetPendingCheckpointQuery())
            ?? throw new InvalidOperationException("Expected the interrupted workout checkpoint to exist.");
        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(false);
        _launcher.Prepare(Plan);

        var load = _sut.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromSeconds(3));
        await FinishAsync(load);

        var entryId = checkpoint.HistoryEntryId ?? throw new InvalidOperationException("Expected the checkpoint to identify its history entry.");
        var ended = (await new WorkoutHistoryService(_rig.History).Handle(new GetWorkoutHistoryQuery()))
            .Single(entry => entry.Id == entryId);
        var duration = checkpoint.TrainingElapsed > TimeSpan.Zero ? checkpoint.TrainingElapsed : TimeSpan.FromMilliseconds(1);
        Assert.That((ended.IsFinalized, ended.Status, ended.CompletedAt, ended.Duration),
            Is.EqualTo((true, WorkoutCompletionStatus.EndedEarly, checkpoint.SavedAt, duration)));
    }

    private Task FinishAsync(Task load) =>
        _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
}
