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
    private ActiveWorkoutCoordinator _execution = null!;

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
        _execution = new ActiveWorkoutCoordinator(_rig.Engine, _rig.Control, _rig.Recovery,
            new WorkoutCueStyleService(_rig.Registry));
        _alerts = Substitute.For<IAlertDisplay>();
        _sut = new ActiveWorkoutViewModel(_execution, new WorkoutHistoryService(_rig.History), _launcher,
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

        await WorkoutRecoveryHistoryAssertions.AssertCheckpointHistoryFinalizedAsync(_rig, checkpoint);
    }

    [Test]
    public Task RecoveryUsesStartedSnapshotWhenRefreshedPlanReusesItsId() =>
        WorkoutRecoveryHistoryAssertions.AssertRecoveryUsesStartedSnapshotAsync(_rig, _sut, _launcher, _alerts, Plan);

    [Test]
    public async Task LoadingHistory_AfterProcessInterruptionShowsSnapshotAndKeepsCheckpointForRecovery()
    {
        using var cts = new CancellationTokenSource();
        var interrupted = _rig.Engine.Handle(new StartWorkoutCommand(Plan), cts.Token);
        await _rig.Pump(TimeSpan.FromSeconds(3));
        await cts.CancelAsync();
        await _rig.PumpUntilDone(interrupted, Limit);
        var checkpointBeforeHistory = await _rig.Recovery.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Execution.Queries.GetPendingCheckpointQuery());

        await WorkoutRecoveryHistoryAssertions.AssertHistoryShowsInterruptedSnapshotAsync(_rig, _execution, checkpointBeforeHistory, Plan);
    }

    [Test]
    public Task LoadingHistory_WhenCheckpointStoreFails_StillShowsSavedEntries() =>
        WorkoutRecoveryHistoryAssertions.AssertSavedHistorySurvivesCheckpointReadFailureAsync(_rig, _execution, Plan);

    [Test]
    public Task TogglingOneRepeatedPlan_UpdatesEveryMatchingHistoryStar() =>
        WorkoutRecoveryHistoryAssertions.AssertRepeatedPlanStarsStaySynchronizedAsync(_rig, _execution, Plan);

    [Test]
    public Task LoadingHistoryDuringGetReady_KeepsTheLiveWorkoutProvisional() =>
        WorkoutRecoveryHistoryAssertions.AssertLiveWorkoutRemainsProvisionalAsync(_rig, _execution, Plan);

    [TestCase(false)]
    [TestCase(true)]
    public async Task HistoryReadFailureDuringRecovery_PreservesCheckpointUntilRecoveryCanBeRetried(bool hasSelectedPlan)
    {
        var checkpoint = await LeaveCheckpointAsync();

        _rig.History.ReadFailing = true;
        if (hasSelectedPlan)
        {
            _launcher.Prepare(Plan);
        }

        await _sut.LoadCommand.ExecuteAsync(null);

        Assert.That(_sut.HasFailed, Is.True);
        Assert.That(await PendingCheckpointAsync(), Is.EqualTo(checkpoint));
        Assert.That(_rig.AudioSession.Begins, Is.EqualTo(1), "only the original interrupted run opened an audio session");

        _rig.History.ReadFailing = false;
        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var retry = CreateViewModel();
        if (hasSelectedPlan)
        {
            _launcher.Prepare(Plan);
        }

        var retryLoad = retry.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromMilliseconds(500));
        Assert.That(retry.HasFailed, Is.False);
        Assert.That(retry.Headline, Is.EqualTo("Paused"));
        Assert.That(await PendingCheckpointAsync(), Is.EqualTo(checkpoint));

        retry.PauseOrResumeCommand.Execute(null);
        await FinishAsync(retryLoad);
        Assert.That(retry.Summary!.WorkoutPlanId, Is.EqualTo(Plan.Id));
    }

    [Test]
    public async Task DecliningRecovery_WhenSecondHistoryReadFails_PreservesCheckpointForRetry()
    {
        var checkpoint = await LeaveCheckpointAsync(failFinalizationWrite: false);
        await DeclineRecoveryWithFailureAsync(checkpoint, failHistoryRead: true);
        await RetryRecoveryAsync();
    }

    [Test]
    public async Task DecliningRecovery_WhenFinalizationWriteFails_PreservesCheckpointForRetry()
    {
        var checkpoint = await LeaveCheckpointAsync(failFinalizationWrite: true);
        await DeclineRecoveryWithFailureAsync(checkpoint, failHistoryRead: false);
        await RetryRecoveryAsync();
    }

    private async Task<WorkoutCheckpoint> LeaveCheckpointAsync(bool failFinalizationWrite = false)
    {
        if (failFinalizationWrite)
        {
            _rig.History.FailAppendOnCall = _rig.History.AppendCalls + 2;
        }

        using var cts = new CancellationTokenSource();
        var interrupted = _rig.Engine.Handle(new StartWorkoutCommand(Plan), cts.Token);
        await _rig.Pump(TimeSpan.FromSeconds(3));
        await cts.CancelAsync();
        await _rig.PumpUntilDone(interrupted, Limit);
        return await PendingCheckpointAsync() ?? throw new InvalidOperationException("Expected the interrupted workout checkpoint to exist.");
    }

    private async Task DeclineRecoveryWithFailureAsync(WorkoutCheckpoint checkpoint, bool failHistoryRead)
    {
        if (failHistoryRead)
        {
            _rig.History.FailReadOnCall = _rig.History.ReadCalls + 2;
        }
        else
        {
            _rig.History.FailAppendOnCall = _rig.History.AppendCalls + 1;
        }

        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(false);
        _launcher.Prepare(Plan);
        await _sut.LoadCommand.ExecuteAsync(null);

        Assert.That(_sut.HasFailed, Is.True);
        Assert.That(await PendingCheckpointAsync(), Is.EqualTo(checkpoint));
        Assert.That(_rig.AudioSession.Begins, Is.EqualTo(1), "the selected workout must not start when history finalization fails");
    }

    private async Task RetryRecoveryAsync()
    {
        _rig.History.FailReadOnCall = null;
        _rig.History.FailAppendOnCall = null;
        _alerts.ConfirmAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        var retry = CreateViewModel();
        _launcher.Prepare(Plan);
        var retryLoad = retry.LoadCommand.ExecuteAsync(null);
        await _rig.Pump(TimeSpan.FromMilliseconds(500));
        Assert.That(retry.HasFailed, Is.False);
        Assert.That(retry.Headline, Is.EqualTo("Paused"));

        retry.PauseOrResumeCommand.Execute(null);
        await FinishAsync(retryLoad);
        Assert.That(retry.Summary!.WorkoutPlanId, Is.EqualTo(Plan.Id));
    }

    private Task<WorkoutCheckpoint?> PendingCheckpointAsync() =>
        _rig.Recovery.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Execution.Queries.GetPendingCheckpointQuery());

    private ActiveWorkoutViewModel CreateViewModel() =>
        new(_execution, new WorkoutHistoryService(_rig.History), _launcher, new ActiveWorkoutTexts(), new WorkoutTexts(), _navigation,
            _alerts, Substitute.For<IAppLogger>(), _rig.Clock);

    private Task FinishAsync(Task load) =>
        _rig.PumpUntilDone(Task.Run(async () => { await load; return 0; }), Limit);
}
