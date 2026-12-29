using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Queries;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution.WorkoutRunFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Checkpointing and recovery of the workout execution service, on a virtual clock.</summary>
[TestFixture]
public sealed class WorkoutCheckpointRecoveryTests
{
    [Test]
    public async Task AContinuedWorkoutKeepsThePaceOfItsCheckpoint()
    {
        var rig = new ExecutionTestRig();
        var engine = rig.EngineStartingFrom(AdaptationFixtures.Service(startingPace: 130));
        var run = engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 10), SimpleRound("r2", 10)), CheckpointAt(1, WorkoutExecutionState.Active, 4, 14)));
        await rig.Pump(TimeSpan.FromSeconds(2));

        Assert.That(engine.Snapshot!.PacePercent, Is.EqualTo(80));
        rig.Control.Handle(new ResumeWorkoutCommand());
        await rig.PumpUntilDone(run, Limit);
    }

    [Test]
    public async Task ExternalCancellation_KeepsTheStartedPlanAndLastCheckpoint()
    {
        var rig = new ExecutionTestRig();
        using var cts = new CancellationTokenSource();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 20))), cts.Token);
        await rig.Pump(TimeSpan.FromSeconds(8));
        await cts.CancelAsync();
        var summary = await rig.PumpUntilDone(run, TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Interrupted));
            Assert.That(summary.HistoryRecorded, Is.True);
            Assert.That(rig.Checkpoints.Stored, Is.Not.Null);
            Assert.That(rig.Checkpoints.Stored!.BlockIndex, Is.EqualTo(0));
            Assert.That(rig.Checkpoints.Stored.State, Is.EqualTo(WorkoutExecutionState.Active));
            Assert.That(rig.Checkpoints.Stored.TrainingElapsed.TotalSeconds, Is.InRange(7.5, 9));
            Assert.That(rig.Checkpoints.Stored.HistoryEntryId, Is.EqualTo(summary.HistoryEntryId));
            Assert.That(rig.Checkpoints.ClearCalls, Is.EqualTo(0));
        });
        var entry = (await rig.History.ListAsync()).Single();
        Assert.That(entry.Plan, Is.EqualTo(Plan(SimpleRound("r1", 20))));
    }

    [Test]
    public async Task ResumeFromCheckpoint_UpdatesTheSameStartedHistoryEntry()
    {
        var rig = new ExecutionTestRig();
        var plan = Plan(SimpleRound("r1", 20));
        using var cts = new CancellationTokenSource();
        var interrupted = rig.Engine.Handle(new StartWorkoutCommand(plan), cts.Token);
        await rig.Pump(TimeSpan.FromSeconds(8));
        await cts.CancelAsync();
        await rig.PumpUntilDone(interrupted, TimeSpan.FromSeconds(5));
        var checkpoint = rig.Checkpoints.Stored!;
        var originalEntry = (await rig.History.ListAsync()).Single();

        var resumed = rig.Engine.Handle(new StartWorkoutCommand(plan, checkpoint));
        rig.Control.Handle(new ResumeWorkoutCommand());
        var summary = await rig.PumpUntilDone(resumed, Limit);
        var entries = await rig.History.ListAsync();

        Assert.Multiple(() =>
        {
            Assert.That(entries, Has.Count.EqualTo(1));
            Assert.That(entries.Single().Id, Is.EqualTo(originalEntry.Id));
            Assert.That(entries.Single().Plan, Is.EqualTo(plan));
            Assert.That(entries.Single().Duration, Is.EqualTo(summary.TrainingElapsed));
            Assert.That(entries.Single().Status, Is.EqualTo(WorkoutCompletionStatus.Completed));
        });
    }

    [Test]
    public async Task Checkpoints_AreThrottledAndMarkPauseAndRest()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 16, 6), SimpleRound("r2", 8))));
        await rig.Pump(TimeSpan.FromSeconds(12));
        Assert.That(rig.Checkpoints.Saves.All(c => c.WorkoutPlanId == "w1" && !c.IsPaused), Is.True);
        rig.Control.Handle(new PauseWorkoutCommand());
        await rig.Pump(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(250));
        Assert.That(rig.Checkpoints.Stored!.IsPaused, Is.True);
        Assert.That(rig.Checkpoints.Stored.State, Is.EqualTo(WorkoutExecutionState.Active));
        rig.Control.Handle(new ResumeWorkoutCommand());
        await rig.Pump(TimeSpan.FromSeconds(7));
        Assert.That(rig.Checkpoints.Saves.Any(c => c.State == WorkoutExecutionState.Resting && c.BlockIndex == 0), Is.True);
        await rig.PumpUntilDone(run, Limit);

        // Command-time saves are throttled to one per 5 s, so a 30 s workout stays far below one save per command.
        Assert.That(rig.Checkpoints.Saves.Count, Is.LessThan(20));
        Assert.That(rig.Checkpoints.Saves.Select(c => c.TrainingElapsed), Is.Ordered);
    }

    private static WorkoutCheckpoint CheckpointAt(int block, WorkoutExecutionState state, double inSegment, double training, int pace = 80, bool paused = true, int drill = 0, double inDrill = 0) =>
        new("w1", DateTimeOffset.UnixEpoch, block, state, paused, TimeSpan.FromSeconds(inSegment), drill, TimeSpan.FromSeconds(inDrill), TimeSpan.FromSeconds(training), pace, [new PaceAdjustment(TimeSpan.FromSeconds(2), pace)]);

    [Test]
    public async Task ResumeFromCheckpoint_StartsPaused_ContinuesMidBlockAtTheSavedPaceAndKeepsTheAdjustments()
    {
        var rig = new ExecutionTestRig();
        var plan = Plan(SimpleRound("r1", 10), SimpleRound("r2", 10));
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan, CheckpointAt(1, WorkoutExecutionState.Active, 4, 14)));
        await rig.Pump(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(1));
        Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Paused));
        Assert.That(rig.Player.Plays, Is.Empty);

        Assert.That(rig.Control.Handle(new ResumeWorkoutCommand()), Is.True);
        var summary = await rig.PumpUntilDone(run, Limit);

        var calls = rig.Player.Plays.Where(p => p.Key.Category == AudioFragmentCategory.Technique).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
            Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(20).Within(0.3));
            Assert.That(rig.Plays("get-ready").Count(), Is.EqualTo(1));
            Assert.That(rig.Plays("round-start").Count(), Is.EqualTo(0), "the interrupted round is not announced again");
            Assert.That(rig.Plays("last-round").Count(), Is.EqualTo(0), "a resumed final round is not announced again");
            Assert.That((calls[1].Start - calls[0].Start).TotalSeconds, Is.EqualTo(2 / 0.8).Within(0.25));
            Assert.That(summary.PaceAdjustments.Select(a => a.PacePercent), Is.EqualTo(new[] { 80 }));
            Assert.That(rig.Engine.Snapshot!.PacePercent, Is.EqualTo(80));
        });
    }

    [Test]
    public async Task ResumeFromCheckpoint_InRest_FinishesTheRestThenRunsTheNextRound()
    {
        var rig = new ExecutionTestRig();
        var plan = Plan(SimpleRound("r1", 6, 10), SimpleRound("r2", 6));
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan, CheckpointAt(0, WorkoutExecutionState.Resting, 7, 13, 100)));
        rig.Control.Handle(new ResumeWorkoutCommand());
        var summary = await rig.PumpUntilDone(run, Limit);

        Assert.Multiple(() =>
        {
            Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(13 + 3 + 6).Within(0.3));
            Assert.That(rig.Plays("rest-start").Count(), Is.EqualTo(0));
            Assert.That(rig.Plays("round-start").Count(), Is.EqualTo(0));
            Assert.That(rig.Plays("last-round").Count(), Is.EqualTo(1));
            Assert.That(rig.Snapshots.Select(s => s.State), Does.Contain(WorkoutExecutionState.Resting));
        });
    }

    [Test]
    public async Task ResumeFromCheckpoint_RestartsTheDrillThatContainedTheInterruption()
    {
        var rig = new ExecutionTestRig();
        var round = WorkoutPlanFixtures.Round("r1", 40, 0, ReferenceTimings.TimedDrill("a", seconds: 20), ReferenceTimings.TimedDrill("b", DrillExecutionMode.ContinuousSequence, 20));
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(round), CheckpointAt(0, WorkoutExecutionState.Active, 25, 25, 100, drill: 1, inDrill: 5)));
        rig.Control.Handle(new ResumeWorkoutCommand());
        var summary = await rig.PumpUntilDone(run, Limit);

        Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(40).Within(0.3));
        Assert.That(rig.Snapshots.Where(s => s.State == WorkoutExecutionState.Active && s.BlockIndex == 0).Select(s => s.DrillIndex).Distinct(), Is.EqualTo(new[] { -1, 1 }));
    }

    [Test]
    public void ResumeFromACheckpointOfAnotherPlanOrOutsideThePlan_IsRejected()
    {
        var rig = new ExecutionTestRig();
        var plan = Plan(SimpleRound("r1", 10));
        var other = new WorkoutCheckpoint("other", DateTimeOffset.UnixEpoch, 0, WorkoutExecutionState.Active, false, TimeSpan.Zero, 0, TimeSpan.Zero, TimeSpan.Zero, 100);
        Assert.Throws<ArgumentException>(() => rig.Engine.Handle(new StartWorkoutCommand(plan, other)));
        Assert.Throws<ArgumentException>(() => rig.Engine.Handle(new StartWorkoutCommand(plan, CheckpointAt(3, WorkoutExecutionState.Active, 1, 1))));
        Assert.Throws<ArgumentException>(() => rig.Engine.Handle(new StartWorkoutCommand(plan, CheckpointAt(0, WorkoutExecutionState.Resting, 1, 1))));
        Assert.Throws<ArgumentException>(() => rig.Engine.Handle(new StartWorkoutCommand(plan, CheckpointAt(0, WorkoutExecutionState.Active, 11, 11))));
        Assert.Throws<ArgumentException>(() => rig.Engine.Handle(new StartWorkoutCommand(plan, CheckpointAt(0, WorkoutExecutionState.Active, 5, 2))));
        Assert.Throws<ArgumentException>(() => rig.Engine.Handle(new StartWorkoutCommand(plan, CheckpointAt(0, WorkoutExecutionState.Active, 5, 5, drill: 2))));
        Assert.Throws<ArgumentException>(() => rig.Engine.Handle(new StartWorkoutCommand(plan, CheckpointAt(0, WorkoutExecutionState.Active, 5, 5, drill: 0, inDrill: 11))));
        Assert.Throws<ArgumentException>(() => rig.Engine.Handle(new StartWorkoutCommand(plan, CheckpointAt(0, WorkoutExecutionState.Preparing, 0, 0))));
        Assert.That(rig.Engine.Snapshot, Is.Null, "a rejected start leaves no run behind");
    }

    [Test]
    public async Task PendingCheckpointQueryAndDiscard_PassThroughToTheStore()
    {
        var rig = new ExecutionTestRig();
        Assert.That(await rig.Recovery.Handle(new GetPendingCheckpointQuery()), Is.Null);
        rig.Checkpoints.Stored = CheckpointAt(0, WorkoutExecutionState.Active, 1, 1);
        Assert.That(await rig.Recovery.Handle(new GetPendingCheckpointQuery()), Is.Not.Null);
        await rig.Recovery.Handle(new DiscardCheckpointCommand());
        Assert.That(rig.Checkpoints.Stored, Is.Null);
    }

    [Test]
    public async Task FailingCheckpointStore_DoesNotStopTheWorkout()
    {
        var rig = new ExecutionTestRig { };
        rig.Checkpoints.Failing = true;
        var summary = await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 6)))), Limit);
        Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
        Assert.That(summary.HistoryRecorded, Is.True);
    }

    [Test]
    public async Task ResumeNearTheEndOfASpokenIntroDrill_RestartsThatDrillInsteadOfSkippingToTheNext()
    {
        var rig = new ExecutionTestRig();
        var round = WorkoutPlanFixtures.Round("r1", 40, 0, ReferenceTimings.TimedDrill("a", DrillExecutionMode.Conditioning, 20), ReferenceTimings.TimedDrill("b", seconds: 20));
        // Round time 21 s is still inside drill "a" (announcement 1.2 s + 20 s countdown): 19 s of its countdown are used.
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(round), CheckpointAt(0, WorkoutExecutionState.Active, 21, 21, 100, drill: 0, inDrill: 19)));
        rig.Control.Handle(new ResumeWorkoutCommand());
        var summary = await rig.PumpUntilDone(run, Limit);

        Assert.That(rig.Plays("thirty-seconds-start").Count() + rig.Plays("20-seconds").Count(), Is.EqualTo(1), "the interrupted drill is announced again");
        Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(40).Within(0.3));
    }

    [Test]
    public async Task Checkpoints_RecordTheDrillAndItsCountdown_AndStayFreshThroughALongSilentDrill()
    {
        var rig = new ExecutionTestRig();
        var plan = Plan(WorkoutPlanFixtures.Round("r1", 40, 0, ReferenceTimings.TimedDrill("a", DrillExecutionMode.TimedSelfPacedRepetition, 30), ReferenceTimings.TimedDrill("b", seconds: 10)));
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));
        await rig.PumpUntilDone(run, Limit);

        var silent = rig.Checkpoints.Saves.Where(c => c.DrillIndex == 0 && c.ElapsedInSegment > TimeSpan.FromSeconds(2)).ToList();
        Assert.That(silent.Count, Is.GreaterThanOrEqualTo(4), "a periodic save at least every 5 s while the coach is silent");
        Assert.That(silent.Select(c => c.ElapsedInDrill), Is.Ordered);
        Assert.That(silent.Max(c => c.ElapsedInDrill).TotalSeconds, Is.InRange(20, 31));
        Assert.That(rig.Checkpoints.Saves.Any(c => c.DrillIndex == 1), Is.True);
    }

    [Test]
    public async Task Checkpoints_StayFreshThroughALongRest()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(SimpleRound("r1", 4, 30), SimpleRound("r2", 4))));
        await rig.PumpUntilDone(run, Limit);
        var restSaves = rig.Checkpoints.Saves.Where(c => c.State == WorkoutExecutionState.Resting).ToList();
        Assert.That(restSaves.Count, Is.GreaterThanOrEqualTo(5));
        Assert.That(restSaves.Max(c => c.ElapsedInSegment).TotalSeconds, Is.GreaterThan(20));
    }
}
