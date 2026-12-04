using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>The next warm-up is drawn only after a workout is over for good, so a workout that can still be continued keeps its warm-up.</summary>
[TestFixture]
public sealed class WarmUpDrawTests
{
    private static int Draw(ExecutionTestRig rig) => rig.WarmUpDraws.Handle(new GetWarmUpDrawQuery());

    [Test]
    public async Task ACompletedWorkout_MovesToTheNextDraw()
    {
        var rig = new ExecutionTestRig();

        var run = rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 60, 0)])));
        await rig.PumpUntilDone(run, TimeSpan.FromMinutes(5));

        Assert.That(Draw(rig), Is.EqualTo(1));
    }

    [Test]
    public async Task AConfirmedStop_MovesToTheNextDraw()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 120, 0)])));
        await rig.Pump(TimeSpan.FromSeconds(10));

        rig.Control.Handle(new RequestStopCommand());
        rig.Control.Handle(new ConfirmStopCommand());
        await rig.PumpUntilDone(run, TimeSpan.FromMinutes(1));

        Assert.That(Draw(rig), Is.EqualTo(1));
    }

    [Test]
    public async Task AFailingSettingsStore_StillCompletesAndClearsTheCheckpoint()
    {
        var rig = new ExecutionTestRig();
        rig.WarmUpDrawSettings.Failing = true;

        var run = rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 60, 0)])));
        await rig.PumpUntilDone(run, TimeSpan.FromMinutes(5));

        Assert.Multiple(() =>
        {
            Assert.That(run.Result.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
            Assert.That(rig.Checkpoints.Stored, Is.Null);
        });
    }

    [Test]
    public async Task AnInterruptedWorkout_KeepsItsDraw()
    {
        var rig = new ExecutionTestRig();
        using var killed = new CancellationTokenSource();
        var run = rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 120, 0)])), killed.Token);
        await rig.Pump(TimeSpan.FromSeconds(10));

        await killed.CancelAsync();
        await rig.PumpUntilDone(run, TimeSpan.FromMinutes(1));

        Assert.That(Draw(rig), Is.Zero);
    }
}
