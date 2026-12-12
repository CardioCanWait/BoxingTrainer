using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Whether a run that was ended early is reported as ended before half of its plan, on a virtual clock.</summary>
[TestFixture]
public sealed class EarlyStopTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);

    // Round 20 s, rest 30 s, round 20 s: 70 s, half of it at 35 s.
    private static WorkoutPlan Plan() => WorkoutPlanFixtures.Workout([
        WorkoutPlanFixtures.Round("r1", 20, 30, WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.Conditioning, 10)),
        WorkoutPlanFixtures.Round("r2", 20, 0, WorkoutPlanFixtures.Drill("d2", DrillExecutionMode.Conditioning, 10)),
    ]);

    private static void Stop(ExecutionTestRig rig)
    {
        Assert.That(rig.Control.Handle(new RequestStopCommand()), Is.True);
        Assert.That(rig.Control.Handle(new ConfirmStopCommand()), Is.True);
    }

    // The lead-in takes under two seconds, which are not part of the plan.
    [TestCase(10, true, Description = "in the first round")]
    [TestCase(30, true, Description = "early in the rest")]
    [TestCase(45, false, Description = "late in the rest")]
    [TestCase(60, false, Description = "in the last round")]
    public async Task AStoppedRun_SaysWhetherHalfOfThePlanWasReached(int seconds, bool beforeHalf)
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan()));
        await rig.Pump(TimeSpan.FromSeconds(seconds));
        Stop(rig);

        var summary = await rig.PumpUntilDone(run, Limit);
        var history = (await rig.History.ListAsync()).Single();

        Assert.Multiple(() =>
        {
            Assert.That((summary.FinalState, summary.EndedBeforeHalf, summary.HistoryRecorded), Is.EqualTo((WorkoutExecutionState.Interrupted, beforeHalf, true)));
            Assert.That(history.Plan, Is.EqualTo(Plan()), "an early stop must retain the full plan that was started");
            Assert.That(history.Status, Is.EqualTo(WorkoutCompletionStatus.EndedEarly));
        });
    }

    [Test]
    public async Task SkippedPartsCountAsPassed()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan()));
        await rig.Pump(TimeSpan.FromSeconds(4));
        rig.Control.Handle(new SkipSegmentCommand());
        await rig.Pump(TimeSpan.FromMilliseconds(500));
        rig.Control.Handle(new SkipSegmentCommand());
        await rig.Pump(TimeSpan.FromSeconds(2));
        Stop(rig);

        var summary = await rig.PumpUntilDone(run, Limit);

        Assert.That(summary.TrainingElapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
        Assert.That(summary.EndedBeforeHalf, Is.False);
    }

    [Test]
    public async Task ASkipJustAccepted_CountsBeforeTheEngineHasMovedOn()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout([
            WorkoutPlanFixtures.Round("r1", 60, 0, WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.Conditioning, 10)),
            WorkoutPlanFixtures.Round("r2", 40, 0, WorkoutPlanFixtures.Drill("d2", DrillExecutionMode.Conditioning, 10)),
        ])));
        await rig.Pump(TimeSpan.FromSeconds(5));
        Assert.That(rig.Control.Handle(new SkipSegmentCommand()), Is.True);
        Stop(rig);

        var summary = await rig.PumpUntilDone(run, Limit);

        Assert.That(summary.EndedBeforeHalf, Is.False);
    }

    // The state changes into and out of a rest are published before the engine has moved to the next part of the plan.
    [TestCase(WorkoutExecutionState.Resting, true, Description = "as the rest starts, 20 s of 70 s are passed")]
    [TestCase(WorkoutExecutionState.Active, false, Description = "as the rest ends, 50 s of 70 s are passed")]
    public async Task AStopAtTheEdgeOfARest_CountsOnlyWhatHasPassed(WorkoutExecutionState entered, bool beforeHalf)
    {
        var rig = new ExecutionTestRig();
        var rested = false;
        var stopped = false;
        rig.Engine.SnapshotChanged += (_, snapshot) =>
        {
            rested |= snapshot.State == WorkoutExecutionState.Resting;
            if (!stopped && rested && snapshot.State == entered)
            {
                stopped = true;
                Stop(rig);
            }
        };
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan()));

        var summary = await rig.PumpUntilDone(run, Limit);

        Assert.That((summary.FinalState, summary.EndedBeforeHalf), Is.EqualTo((WorkoutExecutionState.Interrupted, beforeHalf)));
    }

    [Test]
    public async Task ASkipAsARestStarts_IsRefusedRatherThanAppliedToTheRoundBeforeIt()
    {
        var rig = new ExecutionTestRig();
        bool? accepted = null;
        rig.Engine.SnapshotChanged += (_, snapshot) =>
        {
            if (accepted is null && snapshot.State == WorkoutExecutionState.Resting)
            {
                accepted = false;
                accepted = rig.Control.Handle(new SkipSegmentCommand());
                Stop(rig);
            }
        };
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan()));

        var summary = await rig.PumpUntilDone(run, Limit);

        Assert.That((accepted, summary.EndedBeforeHalf), Is.EqualTo(((bool?)false, true)));
    }

    [Test]
    public async Task TimeSpentPausedDoesNotCount()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan()));
        await rig.Pump(TimeSpan.FromSeconds(10));
        Assert.That(rig.Control.Handle(new PauseWorkoutCommand()), Is.True);
        await rig.Pump(TimeSpan.FromSeconds(60));
        Stop(rig);

        var summary = await rig.PumpUntilDone(run, Limit);

        Assert.That(summary.EndedBeforeHalf, Is.True);
    }

    [Test]
    public async Task ACompletedRun_IsNeverEndedBeforeHalf()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan()));
        await rig.Pump(TimeSpan.FromSeconds(4));
        for (var i = 0; i < 3; i++)
        {
            rig.Control.Handle(new SkipSegmentCommand());
            await rig.Pump(TimeSpan.FromMilliseconds(500));
        }

        var summary = await rig.PumpUntilDone(run, Limit);

        Assert.That((summary.FinalState, summary.EndedBeforeHalf), Is.EqualTo((WorkoutExecutionState.Completed, false)));
    }

    [TestCase(10, true)]
    [TestCase(60, false)]
    public async Task ARecoveredRunEndedBeforeItWentOn_UsesWhereItWasLeft(int seconds, bool beforeHalf)
    {
        var rig = new ExecutionTestRig();
        using var shutdown = new CancellationTokenSource();
        var first = rig.Engine.Handle(new StartWorkoutCommand(Plan()), shutdown.Token);
        await rig.Pump(TimeSpan.FromSeconds(seconds));
        await shutdown.CancelAsync();
        await rig.PumpUntilDone(first, Limit);

        var second = rig.Engine.Handle(new StartWorkoutCommand(Plan(), rig.Checkpoints.Stored));
        await rig.Pump(TimeSpan.FromSeconds(1));
        Stop(rig);
        var summary = await rig.PumpUntilDone(second, Limit);

        Assert.That(summary.EndedBeforeHalf, Is.EqualTo(beforeHalf));
    }
}
