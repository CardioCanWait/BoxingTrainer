using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>The coach's time calls, announcements and encouragement while the engine runs, on a virtual clock with 400 ms fragments.</summary>
[TestFixture]
public sealed class CoachLineRuntimeTests
{
    private const string ManualOnlyCategory = "ManualOnly";
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(10);
    private const double Tolerance = 0.7;

    private static DrillPlan Call(string id, bool finisher = false) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()],
            TimeSpan.FromSeconds(finisher ? 30 : 2), TimeSpan.FromMilliseconds(400), isFinisher: finisher, performTime: ReferenceTimings.Lasting(3));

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

    private static bool IsRoundOpening(string name) =>
        name is "round-start" or "round-middle-go" or "round-middle-next" or "last-round" || name.StartsWith("round-number-", StringComparison.Ordinal);

    private static TimeSpan OpeningStart(ExecutionTestRig rig) => rig.Player.Plays.First(p => IsRoundOpening(p.Key.Name)).Start;

    private static double Offset(ExecutionTestRig rig, string name) =>
        rig.Plays(name).First().Start.TotalSeconds - OpeningStart(rig).TotalSeconds;

    [Test]
    public async Task RoundExercise_IsFittedWithTheLengthOfItsAnnouncement()
    {
        // Only a round leaves an exercise out. With a long announcement the first exercise cannot leave the second its time, while the second still fits.
        var rig = new ExecutionTestRig(new Dictionary<string, int> { ["thirty-seconds-start"] = 5000 });
        var movement = new TechniqueCall("jumping-jacks", TechniqueCategory.Conditioning, StanceLimb.None);
        DrillPlan Exercise(string id) => new(id, WorkoutObjective.Technique, DrillExecutionMode.Conditioning, [movement], TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
        var plan = WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 66, 0, Exercise("e1"), Exercise("e2"), Call("r1-c"))]);

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Plays("jumping-jacks").Count(), Is.EqualTo(1));
            Assert.That(rig.Plays("thirty-seconds-start").Count(), Is.EqualTo(1));
        });
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task CalledRound_SpeaksTheTimeCalls()
    {
        var rig = await RunAsync(WorkoutPlanFixtures.Workout([CalledRound("r1", 120)]));

        Assert.Multiple(() =>
        {
            Assert.That(Offset(rig, "one-minute-left"), Is.EqualTo(60).Within(2.5));
            Assert.That(Offset(rig, "finisher"), Is.EqualTo(90).Within(Tolerance));
            Assert.That(Offset(rig, "twenty-seconds-left"), Is.EqualTo(100).Within(2.5));
            Assert.That(Offset(rig, "ten-seconds-left"), Is.EqualTo(110).Within(2.5));
            Assert.That(rig.Player.OverlapDetected, Is.False);
        });
    }

    [Test]
    public async Task CalledRound_DoesNotAddEncouragementBetweenCalls()
    {
        var rig = await RunAsync(WorkoutPlanFixtures.Workout([CalledRound("r1", 120)]));
        string[] cheers = ["good", "keep-guard-up", "move-around", "stay-sharp", "breathe", "keep-going"];

        Assert.Multiple(() =>
        {
            Assert.That(rig.Player.Plays.Any(p => cheers.Contains(p.Key.Name)), Is.False);
            Assert.That(rig.Player.Plays.Any(p => p.Key.Name == "reset-stance"), Is.False);
        });
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task Rest_IsAnnouncedAndTheLastRoundIsNamed()
    {
        var rig = await RunAsync(WorkoutPlanFixtures.Workout([CalledRound("r1", 40, 60), CalledRound("r2", 40)]));

        Assert.Multiple(() =>
        {
            Assert.That(rig.Plays("rest-start").Count(), Is.EqualTo(1));
            Assert.That(rig.Plays("last-round-coming").Count(), Is.EqualTo(1));
            Assert.That(rig.Plays("last-round").Single().Start, Is.GreaterThan(rig.Plays("round-start").Single().Start));
        });
    }

    [Test]
    public async Task Skip_MovesPastWarmUp()
    {
        var rig = new ExecutionTestRig();
        var plan = WorkoutPlanFixtures.Workout([CalledRound("r1", 40)], warmUp: WorkoutPlanFixtures.Round("w", 120, 20, ReferenceTimings.TimedDrill("w-d", DrillExecutionMode.TimedSelfPacedRepetition, 120)));
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));
        await rig.Pump(TimeSpan.FromSeconds(5));

        Assert.That(rig.Control.Handle(new SkipSegmentCommand()), Is.True);
        Assert.That(rig.Control.Handle(new SkipSegmentCommand()), Is.False, "a skip cannot be requested twice before the workout advances");
        await rig.Pump(TimeSpan.FromSeconds(1));
        Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Resting), "the rest after the warm-up still runs");
        var summary = await rig.PumpUntilDone(run, Limit);

        Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(5 + 20 + 40).Within(2));
    }

    [Test]
    public async Task Skip_EndsACalledCoolDownAndItsTimeCalls()
    {
        var rig = new ExecutionTestRig();
        var plan = WorkoutPlanFixtures.Workout([CalledRound("r1", 40)], coolDown: CalledRound("c", 120));
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));
        while (rig.Engine.Snapshot?.BlockKind != Primitives.Features.Execution.WorkoutBlockKind.CoolDown)
        {
            await rig.Pump(TimeSpan.FromSeconds(1));
        }

        Assert.That(rig.Control.Handle(new SkipSegmentCommand()), Is.True);
        await rig.Pump(TimeSpan.FromSeconds(1));

        Assert.That(run.IsCompleted, Is.True);
        Assert.That((await run).FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
    }

    [Test]
    public async Task Skip_LeavesACommandDrillAtOnce()
    {
        var rig = new ExecutionTestRig();
        var slowCommands = new DrillPlan("w-d", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands,
            [WorkoutPlanFixtures.Jab()], TimeSpan.FromSeconds(120), TimeSpan.FromSeconds(60));
        var plan = WorkoutPlanFixtures.Workout([CalledRound("r1", 40)], warmUp: WorkoutPlanFixtures.Round("w", 120, 20, slowCommands));
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));
        await rig.Pump(TimeSpan.FromSeconds(5));

        Assert.That(rig.Control.Handle(new SkipSegmentCommand()), Is.True);
        await rig.Pump(TimeSpan.FromSeconds(1));

        Assert.That(rig.Engine.Snapshot!.State, Is.EqualTo(WorkoutExecutionState.Resting));
        await rig.PumpUntilDone(run, Limit);
    }

    [Test]
    public async Task History_RecordsTheSourcePlanOfAShortenedWorkout()
    {
        var rig = new ExecutionTestRig();
        var plan = Primitives.Features.Workouts.PureOptionalBlocks.Apply(
            WorkoutPlanFixtures.Workout([CalledRound("r1", 40)], coolDown: CalledRound("c", 40)), includeWarmUp: true, includeCoolDown: false);

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);

        var entry = (await rig.History.ListAsync()).Single();
        Assert.Multiple(() =>
        {
            Assert.That(entry.WorkoutPlanId, Is.EqualTo("w1"));
            Assert.That(entry.Plan, Is.EqualTo(plan), "history must keep the exact shortened plan started by the run");
            Assert.That(entry.Status, Is.EqualTo(WorkoutCompletionStatus.Completed));
        });
    }

    [Test]
    public async Task CheckpointDuringALongCall_StillFitsItsPlanAndResumes()
    {
        var rig = new ExecutionTestRig(new Dictionary<string, int> { ["jab"] = 3000, ["cross"] = 3000 });
        var plan = WorkoutPlanFixtures.Workout([CalledRound("r1", 40)]);
        var first = rig.Engine.Handle(new StartWorkoutCommand(plan));
        await rig.Pump(TimeSpan.FromSeconds(7));
        rig.Control.Handle(new PauseWorkoutCommand());
        await ExecutionTestRig.Settle();
        var checkpoint = rig.Checkpoints.Stored!;
        rig.Control.Handle(new RequestStopCommand());
        rig.Control.Handle(new ConfirmStopCommand());
        await rig.PumpUntilDone(first, Limit);

        Assert.That(checkpoint.ElapsedInDrill, Is.EqualTo(TimeSpan.Zero), "a call restarts when resumed");
        var resumed = rig.Engine.Handle(new StartWorkoutCommand(plan, checkpoint));
        rig.Control.Handle(new ResumeWorkoutCommand());
        Assert.That((await rig.PumpUntilDone(resumed, Limit)).FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
    }

    [Category(ManualOnlyCategory)]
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
        var slow = new[] { "good", "keep-going", "stay-sharp", "keep-guard-up", "move-around", "breathe" }.ToDictionary(n => n, _ => 6000);
        var rig = new ExecutionTestRig(slow);
        var plan = WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 40, 0, Call("a"), Call("f", finisher: true))]);

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);

        Assert.That(Offset(rig, "finisher"), Is.EqualTo(10).Within(Tolerance));
    }

    [Test]
    public async Task ATimeCallThatWouldOutlastTheRound_IsDropped()
    {
        var slow = new Dictionary<string, int> { ["ten-seconds-left"] = 15000 };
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

    private static DrillPlan Exercise(string id) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.Conditioning, [new TechniqueCall("jumping-jacks", TechniqueCategory.WarmUp)],
            TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));

    [Test]
    public async Task WarmUpExercise_IsAnnouncedAndCountedDown()
    {
        var warmUp = WorkoutPlanFixtures.Round("w", 33, 0, Exercise("w-1"));
        var rig = await RunAsync(WorkoutPlanFixtures.Workout([CalledRound("r1", 40)], warmUp: warmUp));

        var start = rig.Plays("jumping-jacks").First().Start.TotalSeconds;
        var announced = rig.Plays("thirty-seconds-start").First().End!.Value.TotalSeconds;
        Assert.Multiple(() =>
        {
            Assert.That(announced - start, Is.LessThan(2), "name, then thirty seconds");
            Assert.That(rig.Plays("twenty-seconds-left").First().Start.TotalSeconds - start, Is.EqualTo(10).Within(Tolerance), "counted from the start of the exercise time");
            Assert.That(rig.Plays("ten-seconds-left").First().Start.TotalSeconds - start, Is.EqualTo(20).Within(Tolerance));
        });
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task WarmUpAndCoolDown_LastExactlyTheirLength_HoweverLongTheAnnouncementsAre()
    {
        var rig = new ExecutionTestRig(new Dictionary<string, int> { ["jumping-jacks"] = 8000 });
        var warmUp = WorkoutPlanFixtures.Round("w", 60, 0, Exercise("w-1"), Exercise("w-2"));
        var coolDown = WorkoutPlanFixtures.Round("c", 60, 0, Exercise("c-1"), Exercise("c-2"));

        var summary = await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(
            WorkoutPlanFixtures.Workout([CalledRound("r1", 40)], warmUp: warmUp, coolDown: coolDown))), Limit);

        var names = rig.Plays("jumping-jacks").Select(p => p.Start.TotalSeconds).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(names, Has.Count.EqualTo(4), "every exercise is announced");
            Assert.That(names[1] - names[0], Is.EqualTo(30).Within(Tolerance), "the announcement is inside the exercise time");
            Assert.That(names[3] - names[2], Is.EqualTo(30).Within(Tolerance));
            Assert.That(OpeningStart(rig).TotalSeconds - names[0], Is.EqualTo(60).Within(Tolerance));
            Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(60 + 40 + 60).Within(Tolerance));
        });
    }

    [Category(ManualOnlyCategory)]
    [TestCase(3)]
    [TestCase(5)]
    public async Task APlannedWarmUp_RunsExactlyItsSetLength(int minutes)
    {
        var matrix = TransitionMatrix.Create(TechniqueCatalog.Default, SportRuleset.Boxing, SkillLevel.Beginner);
        var warmUp = new WarmUpCoolDownPlanner(matrix, 7).WarmUp("w", 5, TimeSpan.Zero, TimeSpan.FromMinutes(minutes))!;

        var rig = await RunAsync(WorkoutPlanFixtures.Workout([CalledRound("r1", 40)], warmUp: warmUp));

        var clockStart = rig.Player.Plays[0].End!.Value.TotalSeconds;
        Assert.That(OpeningStart(rig).TotalSeconds - clockStart, Is.EqualTo(minutes * 60).Within(Tolerance));
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task WarmUpAndCoolDownExercises_HearNoFightingInstructions()
    {
        RoundPlan Block(string id) => WorkoutPlanFixtures.Round(id, 210, 0, [.. Enumerable.Range(0, 7).Select(i => Exercise($"{id}-{i}"))]);

        var rig = await RunAsync(WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 120, 0)], warmUp: Block("w"), coolDown: Block("c")));

        var heard = rig.Player.Plays.Select(p => p.Key.Name).ToList();
        var coolDown = heard.Skip(heard.IndexOf("round-end")).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(heard, Has.None.AnyOf("keep-guard-up", "reset-stance", "move-around", "stay-sharp"));
            Assert.That(coolDown.Count(n => n == "breathe"), Is.EqualTo(7));
            Assert.That(coolDown, Has.None.AnyOf("good", "keep-going"));
        });
    }

    [Test]
    public async Task WarmUpAndCoolDown_SuppressOptionalHintsWhenExternalAudioIsPlaying()
    {
        RoundPlan Block(string id) => WorkoutPlanFixtures.Round(id, 120, 0,
            Exercise($"{id}-1"), Exercise($"{id}-2"));
        var rig = new ExecutionTestRig();
        rig.AudioSession.IsExternalAudioPlaying = true;
        var plan = WorkoutPlanFixtures.Workout([CalledRound("r1", 40, 0)], warmUp: Block("w"), coolDown: Block("c"));

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);

        Assert.That(rig.Player.Plays.Select(p => p.Key.Name), Has.None.AnyOf("breathe", "good", "keep-going", "stay-sharp"));
    }

    [Test]
    public async Task WarmUpAndCoolDown_AllowCalmHintsWhenExternalAudioIsInactive()
    {
        RoundPlan Block(string id) => WorkoutPlanFixtures.Round(id, 120, 0, Exercise($"{id}-1"), Exercise($"{id}-2"));
        var rig = new ExecutionTestRig();
        var plan = WorkoutPlanFixtures.Workout([CalledRound("r1", 40, 0)], warmUp: Block("w"), coolDown: Block("c"));

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);

        Assert.That(rig.Player.Plays.Any(play => play.Key.Name is "breathe" or "good" or "keep-going"), Is.True);
    }

    [Category(ManualOnlyCategory)]
    [TestCase(1)]
    [TestCase(2)]
    public async Task ARecoveredWarmUp_StillLastsExactlyItsLength(int exercise)
    {
        var slow = new Dictionary<string, int> { ["jumping-jacks"] = 8000 };
        var plan = WorkoutPlanFixtures.Workout([CalledRound("r1", 40)], warmUp: WorkoutPlanFixtures.Round("w", 60, 0, Exercise("w-1"), Exercise("w-2")));
        var first = new ExecutionTestRig(slow);
        await first.PumpUntilDone(first.Engine.Handle(new StartWorkoutCommand(plan)), Limit);
        var saved = first.Checkpoints.Saves.Last(c => c.BlockIndex == 0 && c.State == WorkoutExecutionState.Active && c.DrillIndex == exercise - 1);
        var rig = new ExecutionTestRig(slow);

        var run = rig.Engine.Handle(new StartWorkoutCommand(plan, saved));
        rig.Control.Handle(new ResumeWorkoutCommand());
        await rig.Pump(TimeSpan.FromSeconds(1));
        var resumed = rig.Engine.Snapshot!;
        var summary = await rig.PumpUntilDone(run, Limit);

        Assert.Multiple(() =>
        {
            Assert.That(resumed.SegmentDuration, Is.EqualTo(TimeSpan.FromSeconds(60)));
            Assert.That(summary.FinalState, Is.EqualTo(WorkoutExecutionState.Completed));
            Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(60 + 40).Within(Tolerance));
        });
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task CalledWarmUp_GetsNoRoundTimeCalls()
    {
        var warmUp = WorkoutPlanFixtures.Round("w", 100, 0, Call("w-a"), Call("w-b"));
        var rig = await RunAsync(WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 20, 0, Call("r1-a"))], warmUp: warmUp));

        Assert.That(rig.Player.Plays.Select(p => p.Key.Name).TakeWhile(n => !IsRoundOpening(n)), Has.None.AnyOf("one-minute-left", "ten-seconds-left"), "during the warm-up");
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task CoolDownExercise_ThatTheVoicePackCannotName_StillRunsItsWholeTime()
    {
        var coolDown = WorkoutPlanFixtures.Round("c", 60, 0, Exercise("c-1"), Exercise("c-2"));

        var rig = new ExecutionTestRig("jumping-jacks");

        var summary = await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout([CalledRound("r1", 40)], coolDown: coolDown))), Limit);

        var afterRound = rig.Player.Plays.SkipWhile(p => p.Key.Name != "round-end").Select(p => p.Key.Name).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(rig.Plays("jumping-jacks"), Is.Empty);
            Assert.That(afterRound.Count(n => n.StartsWith("ten-seconds-left", StringComparison.Ordinal)), Is.EqualTo(2), "both exercises are counted down");
            Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(40 + 2 * 30).Within(Tolerance), "no silent wait after the closing exercise");
        });
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task OldStyleRound_GetsNoTimeCallsOrEncouragement()
    {
        var rig = await RunAsync(WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 90, 0)]));

        Assert.That(rig.Player.Plays.Select(p => p.Key.Name), Has.None.AnyOf("one-minute-left", "ten-seconds-left", "good", "keep-going"));
    }
}
