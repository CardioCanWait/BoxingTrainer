using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Checks that spoken spacing and strike-based performance time reach workout scheduling as separate values.</summary>
[TestFixture]
public sealed class CombinationTimingRuntimeTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan TickTolerance = TimeSpan.FromMilliseconds(100);

    private static DrillPlan Call(string id, params TechniqueCall[] moves) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, moves,
            TimeSpan.FromSeconds(6), TimeSpan.Zero, performTime: TimeSpan.FromMilliseconds(2860));

    private static WorkoutPlan Plan(params DrillPlan[] drills) => WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 6, 0, drills)]);

    [TestCase(100)]
    [TestCase(150)]
    public async Task PerformanceMultiplier_ScalesTheRuntimeStrikeSum(int multiplier)
    {
        var rig = ExecutionTestRig.WithPerformanceTime(multiplier);
        var plan = Plan(Call("a", WorkoutPlanFixtures.Jab()));

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit, Tick);

        var jabs = rig.Plays("jab").ToArray();
        var expected = PureCommandSchedule.CombinationPerformWait([TechniqueCatalog.Default.Get("jab")], plan.SkillLevel, multiplier, 100);
        Assert.That(jabs[1].Start - jabs[0].End!.Value, Is.EqualTo(expected).Within(TickTolerance));
    }

    [Test]
    public async Task PerformanceInterval_SumsEachTypedStrikeWithoutRecallOrResetTime()
    {
        var rig = ExecutionTestRig.WithPerformanceTime(100);
        var plan = Plan(Call("a", WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()));
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit, Tick);

        var jab = rig.Plays("jab").First();
        var cross = rig.Plays("cross").First();
        var firstNextCall = rig.Plays("jab").Skip(1).First();
        var expected = PureCommandSchedule.CombinationPerformWait(
            [TechniqueCatalog.Default.Get("jab"), TechniqueCatalog.Default.Get("cross")], plan.SkillLevel, 100, 100);
        Assert.That(firstNextCall.Start - cross.End!.Value, Is.EqualTo(expected).Within(TickTolerance));
        Assert.That(jab.Start, Is.LessThan(cross.Start));
    }

    [Test]
    public async Task AnnouncementSpacing_AffectsOnlyTheGapBetweenStrikes()
    {
        var rig = ExecutionTestRig.WithPerformanceTime(100, commandSpacingMilliseconds: 250);
        var plan = Plan(Call("a", WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()));

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit, Tick);

        var jab = rig.Plays("jab").First();
        var cross = rig.Plays("cross").First();
        var nextJab = rig.Plays("jab").Skip(1).First();
        Assert.That((cross.Start - jab.End!.Value).TotalMilliseconds, Is.EqualTo(250).Within(60));
        Assert.That(nextJab.Start - cross.End!.Value,
            Is.EqualTo(PureCommandSchedule.CombinationPerformWait([TechniqueCatalog.Default.Get("jab"), TechniqueCatalog.Default.Get("cross")],
                Plan(Call("a", WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross())).SkillLevel, 100, 100)).Within(TickTolerance));
    }

    [Test]
    public async Task VoiceSpeedAndAnnouncementSpacing_DoNotChangeTheRuntimePerformanceInterval()
    {
        static async Task<TimeSpan> Interval(int spacing, int voiceSpeed)
        {
            var rig = ExecutionTestRig.WithTimingSettings(100, spacing, voiceSpeed);
            var plan = Plan(Call("a", WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()));
            await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit, Tick);
            var calls = rig.Plays("jab").ToArray();
            var lastStrike = rig.Plays("cross").First();
            return calls[1].Start - lastStrike.End!.Value;
        }

        var defaultInterval = await Interval(0, PureVoiceSpeed.MinimumPercent);
        var fineTunedInterval = await Interval(750, PureVoiceSpeed.MaximumPercent);

        Assert.That(fineTunedInterval, Is.EqualTo(defaultInterval).Within(TickTolerance));
    }

    [Test]
    public async Task SettingsRefresh_UpdatesTheMultiplierUsedByTheLiveWorkout()
    {
        var rig = ExecutionTestRig.WithPerformanceTime(100);
        var plan = Plan(Call("a", WorkoutPlanFixtures.Jab()));
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));
        while (rig.Plays("jab").Count() < 2 && !run.IsCompleted)
        {
            await rig.Pump(Tick, Tick);
        }

        rig.PerformanceTime.Handle(new SavePerformanceTimeMultiplierCommand(150));
        rig.SettingsRefresh.Handle(new RefreshWorkoutSettingsCommand());

        await rig.PumpUntilDone(run, Limit, Tick);
        var jabs = rig.Plays("jab").ToArray();
        var expected = PureCommandSchedule.CombinationPerformWait([TechniqueCatalog.Default.Get("jab")], plan.SkillLevel, 150, 100);
        Assert.That(jabs[2].Start - jabs[1].End!.Value, Is.EqualTo(expected).Within(TickTolerance));
    }

    [Test]
    public async Task PauseDuringPerformanceWait_PreservesTheRemainingWait()
    {
        var rig = ExecutionTestRig.WithPerformanceTime(100);
        var plan = Plan(Call("a", WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()));
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));

        while (rig.Plays("cross").FirstOrDefault()?.End is null && !run.IsCompleted)
        {
            await rig.Pump(Tick, Tick);
        }

        var crossEnd = rig.Plays("cross").First().End!.Value;
        await rig.Pump(TimeSpan.FromMilliseconds(100), Tick);
        Assert.That(rig.Control.Handle(new PauseWorkoutCommand()), Is.True);
        var workoutElapsedWhenPaused = rig.Engine.Snapshot!.SegmentElapsed;
        var jabsBeforePause = rig.Plays("jab").Count();
        await rig.Pump(TimeSpan.FromSeconds(2), Tick);
        Assert.That(rig.Engine.Snapshot!.SegmentElapsed, Is.EqualTo(workoutElapsedWhenPaused), "workout time stays frozen while paused");
        Assert.That(rig.Plays("jab").Count(), Is.EqualTo(jabsBeforePause), "the next call does not start during the pause");

        Assert.That(rig.Control.Handle(new ResumeWorkoutCommand()), Is.True);
        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        await rig.PumpUntilDone(run, TimeSpan.FromSeconds(10), Tick);

        var nextJab = rig.Plays("jab").Skip(1).First();
        var expected = PureCommandSchedule.CombinationPerformWait([TechniqueCatalog.Default.Get("jab"), TechniqueCatalog.Default.Get("cross")],
            plan.SkillLevel, 100, 120);
        var due = crossEnd + expected + TimeSpan.FromSeconds(2);
        var paceCueEnd = rig.Plays("speeding-up").Single().End!.Value;
        if (paceCueEnd > due)
        {
            due = paceCueEnd;
        }
        due += TimeSpan.FromMilliseconds(150); // AudioInstructionService's queued-cue handover gap.

        Assert.That(nextJab.Start, Is.EqualTo(due).Within(TickTolerance));
    }
}
