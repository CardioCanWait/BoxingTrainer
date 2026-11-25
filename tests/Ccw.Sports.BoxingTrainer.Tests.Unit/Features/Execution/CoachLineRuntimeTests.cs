using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>The coach's time calls, announcements and encouragement while the engine runs, on a virtual clock with 400 ms fragments.</summary>
[TestFixture]
public sealed class CoachLineRuntimeTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(10);
    private const double Tolerance = 0.7;

    private static DrillPlan Call(string id, bool finisher = false) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()],
            TimeSpan.FromSeconds(finisher ? 30 : 2), TimeSpan.FromMilliseconds(400), isFinisher: finisher, performTime: TimeSpan.FromSeconds(3));

    private static RoundPlan CalledRound(string id, int seconds, int rest = 0)
    {
        var calls = Enumerable.Range(0, (seconds - 30) / 2).Select(i => Call($"{id}-c{i}"));
        return WorkoutPlanFixtures.Round(id, seconds, rest, [.. calls, Call(id + "-f", finisher: true)]);
    }

    private static async Task<ExecutionTestRig> RunAsync(WorkoutPlan plan, params string[] missing)
    {
        var rig = new ExecutionTestRig(missing);
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);
        return rig;
    }

    private static double Offset(ExecutionTestRig rig, string name) =>
        rig.Plays(name).First().Start.TotalSeconds - rig.Plays("round-start").First().Start.TotalSeconds;

    [Test]
    public async Task CalledRound_SpeaksTheTimeCalls()
    {
        var rig = await RunAsync(WorkoutPlanFixtures.Workout([CalledRound("r1", 120)]));

        Assert.Multiple(() =>
        {
            Assert.That(Offset(rig, "one-minute-left"), Is.EqualTo(60).Within(2.5));
            Assert.That(Offset(rig, "finisher"), Is.EqualTo(90).Within(Tolerance));
            Assert.That(Offset(rig, "20-seconds"), Is.EqualTo(100).Within(2.5));
            Assert.That(Offset(rig, "ten-seconds-left"), Is.EqualTo(110).Within(2.5));
            Assert.That(rig.Player.OverlapDetected, Is.False);
        });
    }

    [Test]
    public async Task CalledRound_EncouragesBetweenCalls()
    {
        var rig = await RunAsync(WorkoutPlanFixtures.Workout([CalledRound("r1", 120)]));
        string[] cheers = ["good", "keep-guard-up", "move-around", "stay-sharp", "breathe", "keep-going", "reset-stance"];

        Assert.That(rig.Player.Plays.Count(p => cheers.Contains(p.Key.Name)), Is.InRange(2, 6));
    }

    [Test]
    public async Task Rest_IsAnnouncedAndTheLastRoundIsNamed()
    {
        var rig = await RunAsync(WorkoutPlanFixtures.Workout([CalledRound("r1", 40, 60), CalledRound("r2", 40)]));

        Assert.Multiple(() =>
        {
            Assert.That(rig.Plays("rest-start").Count(), Is.EqualTo(1));
            Assert.That(rig.Plays("last-round-coming").Count(), Is.EqualTo(1));
            Assert.That(rig.Plays("last-round").Single().Start, Is.LessThan(rig.Plays("round-start").Last().Start));
        });
    }

    [Test]
    public async Task RestOpening_IsSpokenWhenSavingTheCheckpointTakesTime()
    {
        var rig = new ExecutionTestRig();
        rig.Checkpoints.SaveDelay = () => Task.Delay(TimeSpan.FromMilliseconds(300), rig.Clock);

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout([CalledRound("r1", 40, 60), CalledRound("r2", 40)]))), Limit);

        Assert.That(rig.Plays("rest-start").Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task SlowEncouragement_NeverDelaysTheFinisher()
    {
        var slow = new[] { "good", "keep-going", "stay-sharp", "keep-guard-up", "move-around", "breathe", "reset-stance" }.ToDictionary(n => n, _ => 6000);
        var rig = new ExecutionTestRig(slow);
        var plan = WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 40, 0, Call("a"), Call("f", finisher: true))]);

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);

        Assert.That(Offset(rig, "finisher"), Is.EqualTo(10).Within(Tolerance));
    }

    [Test]
    public async Task ATimeCallThatWouldOutlastTheRound_IsDropped()
    {
        var slow = new[] { "ten-seconds-left", "ten-seconds-left-2", "ten-seconds-left-3" }.ToDictionary(n => n, _ => 15000);
        var rig = new ExecutionTestRig(slow);

        var summary = await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout([CalledRound("r1", 40)]))), Limit);

        Assert.Multiple(() =>
        {
            Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(40).Within(Tolerance));
            Assert.That(rig.Plays("ten-seconds-left"), Is.Empty);
        });
    }

    [Test]
    public async Task AFailingTimeCall_EndsTheRunInsteadOfHangingIt()
    {
        var rig = new ExecutionTestRig();
        var plan = WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 40, 0, Call("a"), Call("f", finisher: true))]);
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));
        await rig.Pump(TimeSpan.FromSeconds(9));

        rig.FailNextVoicePackLookup();
        await rig.Pump(TimeSpan.FromSeconds(40));

        Assert.That(run.IsCompleted, Is.True);
        Assert.That(run.Exception?.InnerException, Is.InstanceOf<InvalidOperationException>());
    }

    [Test]
    public async Task AMissingWording_IsReplacedByAnotherOne()
    {
        var rig = await RunAsync(WorkoutPlanFixtures.Workout([CalledRound("r1", 40)]), "finisher");

        Assert.That(rig.Plays("finisher-2").Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task OldStyleRound_GetsNoTimeCallsOrEncouragement()
    {
        var rig = await RunAsync(WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 90, 0)]));

        Assert.That(rig.Player.Plays.Select(p => p.Key.Name), Has.None.AnyOf("one-minute-left", "ten-seconds-left", "good", "keep-going"));
    }
}
