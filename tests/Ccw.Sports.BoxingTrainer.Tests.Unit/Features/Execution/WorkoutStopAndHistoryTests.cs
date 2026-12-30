using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution.WorkoutRunFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Two-step stop and the history entry of started, completed and partial workouts, on a virtual clock.</summary>
[TestFixture]
public sealed class WorkoutStopAndHistoryTests
{
    [Test]
    public async Task StopRequestPausesAndCancelResumes()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 10))));
        Assert.That(rig.Control.Handle(new ConfirmStopCommand()), Is.False, "confirm needs a request first");
        await rig.Pump(TimeSpan.FromSeconds(3));

        Assert.That(rig.Control.Handle(new RequestStopCommand()), Is.True);
        Assert.That(rig.Control.Handle(new RequestStopCommand()), Is.False);
        var snapshot = rig.Engine.Snapshot!;
        Assert.That(snapshot.State, Is.EqualTo(WorkoutExecutionState.Paused));
        Assert.That(snapshot.StopRequested, Is.True);
        await rig.Pump(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(1));
        Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Paused));

        Assert.That(rig.Control.Handle(new CancelStopCommand()), Is.True);
        Assert.That(rig.Control.Handle(new CancelStopCommand()), Is.False);
        Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Active));
        Assert.That(rig.Engine.Snapshot!.StopRequested, Is.False);

        var summary = await rig.PumpUntilDone(run, Limit);
        Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
    }

    [Test]
    public async Task StopRequestedWhileAlreadyPaused_CancelLeavesItPaused()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 10))));
        await rig.Pump(TimeSpan.FromSeconds(3));
        rig.Control.Handle(new PauseWorkoutCommand());
        Assert.That(rig.Control.Handle(new RequestStopCommand()), Is.True);
        Assert.That(rig.Control.Handle(new CancelStopCommand()), Is.True);
        Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Paused));
        rig.Control.Handle(new ResumeWorkoutCommand());
        Assert.That((await rig.PumpUntilDone(run, Limit)).FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
    }

    private static async Task<(ExecutionTestRig Rig, Primitives.Features.Execution.WorkoutRunSummary Summary)> RunAndConfirmStopAsync()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 20))));
        await rig.Pump(TimeSpan.FromSeconds(5));
        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        await rig.Pump(TimeSpan.FromSeconds(2));
        rig.Control.Handle(new RequestStopCommand());
        Assert.That(rig.Control.Handle(new ConfirmStopCommand()), Is.True);
        return (rig, await rig.PumpUntilDone(run, TimeSpan.FromSeconds(5)));
    }

    [Test]
    public async Task ConfirmedStop_InterruptsAndRecordsAPartialSession()
    {
        var (rig, summary) = await RunAndConfirmStopAsync();
        var entry = (await rig.History.ListAsync()).Single();

        Assert.Multiple(() =>
        {
            Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Interrupted));
            Assert.That(summary.HistoryRecorded, Is.True);
            Assert.That(entry.Status, Is.EqualTo(WorkoutCompletionStatus.EndedEarly));
            Assert.That(entry.Duration, Is.EqualTo(summary.TrainingElapsed));
            Assert.That(entry.Duration.TotalSeconds, Is.InRange(5, 9));
            Assert.That(entry.WorkoutPlanId, Is.EqualTo("w1"));
            Assert.That(entry.PaceAdjustments.Select(a => a.PacePercent), Is.EqualTo(new[] { 120 }));
        });
    }

    [Test]
    public async Task ConfirmedStop_ClearsTheCheckpoint()
    {
        var (rig, _) = await RunAndConfirmStopAsync();
        Assert.That(rig.Checkpoints.Stored, Is.Null);
        Assert.That(rig.Checkpoints.ClearCalls, Is.EqualTo(1));
        Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Interrupted));
    }

    [Test]
    public async Task ConfirmedStopBeforeAnyTraining_StillKeepsTheStartedPlanInHistory()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 10))));
        rig.Control.Handle(new RequestStopCommand());
        rig.Control.Handle(new ConfirmStopCommand());
        var summary = await rig.PumpUntilDone(run, TimeSpan.FromSeconds(5));

        Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Interrupted));
        var entry = (await rig.History.ListAsync()).Single();
        Assert.That(summary.HistoryRecorded, Is.True);
        Assert.That(entry.Plan, Is.EqualTo(Plan(SimpleRound("r1", 10))));
        Assert.That(entry.Status, Is.EqualTo(WorkoutCompletionStatus.EndedEarly));
    }

    [Test]
    public async Task StartedPlanIsWrittenImmediatelyAndFinalizedOnTheSameHistoryEntry()
    {
        var rig = new ExecutionTestRig();
        var plan = Plan(SimpleRound("r1", 6));
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));
        var started = (await rig.History.ListAsync()).Single();

        Assert.Multiple(() =>
        {
            Assert.That(started.Plan, Is.EqualTo(plan));
            Assert.That(started.Status, Is.EqualTo(WorkoutCompletionStatus.EndedEarly));
            Assert.That(started.Duration, Is.EqualTo(TimeSpan.FromMilliseconds(1)));
        });

        var summary = await rig.PumpUntilDone(run, Limit);
        var completed = (await rig.History.ListAsync()).Single();
        Assert.Multiple(() =>
        {
            Assert.That(summary.HistoryEntryId, Is.EqualTo(started.Id));
            Assert.That(completed.Id, Is.EqualTo(started.Id));
            Assert.That(completed.Plan, Is.EqualTo(plan));
            Assert.That(completed.Status, Is.EqualTo(WorkoutCompletionStatus.Completed));
        });
    }

    [Test]
    public async Task CompletedWorkout_RecordsFullSessionAndClearsTheCheckpoint()
    {
        var rig = new ExecutionTestRig();
        var summary = await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 6, 4), SimpleRound("r2", 6)))), Limit);

        var entries = await rig.History.ListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(summary.HistoryRecorded, Is.True);
            Assert.That(entries.Single().Status, Is.EqualTo(WorkoutCompletionStatus.Completed));
            Assert.That(entries.Single().Duration.TotalSeconds, Is.EqualTo(16).Within(0.2));
            Assert.That(entries.Single().Sport, Is.EqualTo(CombatSport.Boxing));
            Assert.That(rig.Checkpoints.Stored, Is.Null);
            Assert.That(rig.Checkpoints.ClearCalls, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task FailingInitialHistoryWrite_PreventsStartingWithoutARecoverablePlanSnapshot()
    {
        var rig = new ExecutionTestRig();
        rig.History.Failing = true;
        var execution = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 6))));

        Assert.ThrowsAsync<UserDataStoreException>(async () => await execution);
        Assert.That(rig.AudioSession.Begins, Is.Zero);
        Assert.That(rig.AudioSession.Ends, Is.Zero);
        Assert.That(rig.Checkpoints.Stored, Is.Null);
        Assert.That(rig.Checkpoints.Saves, Is.Empty);
        Assert.That(await rig.History.ListAsync(), Is.Empty);
        Assert.That(rig.Checkpoints.ClearCalls, Is.EqualTo(0));
    }
}
