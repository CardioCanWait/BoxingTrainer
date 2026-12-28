using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Shared called-combination plans and playback helpers used by runtime tests with a virtual audio clock.</summary>
public abstract class CalledCombinationRuntimeTestBase
{
    private protected const string ManualOnlyCategory = "ManualOnly";
    private protected static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);
    private protected static readonly TimeSpan OriginalEffectDuration = PureAudioEffect.Duration(AudioEffectCue.CombinationChange);
    // Keep an older saved interval in these plans to verify it no longer inserts a pause inside called combinations.
    private protected static readonly TimeSpan LegacyCommandInterval = ReferenceTimings.MovePauseHeardAs(460);
    private protected const double Tolerance = 0.25;

    private protected static DrillPlan Call(string id, double performSeconds = 3, params TechniqueCall[] techniques) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            techniques.Length == 0 ? [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()] : techniques,
            TimeSpan.FromSeconds(2), LegacyCommandInterval, performTime: ReferenceTimings.Lasting(performSeconds));

    private protected static DrillPlan Finisher(double performSeconds = 3) =>
        new("finisher", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross(), WorkoutPlanFixtures.RearLowKick()],
            TimeSpan.FromSeconds(30), LegacyCommandInterval, isFinisher: true, performTime: ReferenceTimings.Lasting(performSeconds));

    private protected static WorkoutPlan Plan(int seconds, params DrillPlan[] drills) =>
        WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", seconds, 0, drills)]);

    private protected static TimeSpan StrikeWait(DrillPlan drill, int pace) =>
        PureCommandSchedule.CombinationPerformWait(drill.Techniques.Select(call => TechniqueCatalog.Default.Get(call.TechniqueId)).ToArray(),
            SkillLevel.Beginner, PerformanceTimeMultiplier.DefaultPercent, pace, drill.Focus);

    private protected static List<double> Starts(ExecutionTestRig rig, string name) => [.. rig.Plays(name).Select(p => p.Start.TotalSeconds)];

    private protected static double RoundOpening(ExecutionTestRig rig) => rig.Player.Plays.First(p =>
        p.Key.Name is "round-start" or "round-middle-go" or "round-middle-next" or "last-round" || p.Key.Name.StartsWith("round-number-", StringComparison.Ordinal))
        .Start.TotalSeconds;

    private protected static async Task<TimeSpan> AdjustPaceDuringFirstJabAsync(ExecutionTestRig rig, PaceDirection direction, Task run)
    {
        var fineStep = TimeSpan.FromMilliseconds(10);
        while (!rig.Plays("jab").Any() && !run.IsCompleted)
        {
            await rig.Pump(fineStep, fineStep);
        }

        var activeJab = rig.Plays("jab").Single();
        Assert.That(activeJab.End, Is.Null, "the pace changes happen while the first recorded move is still playing");
        rig.Control.Handle(new AdjustPaceCommand(direction));
        rig.Control.Handle(new AdjustPaceCommand(direction));
        return activeJab.Start;
    }

    private protected static List<int> SpokenMoves(ExecutionTestRig rig) =>
        rig.Snapshots.Select(s => s.SpokenMove).Aggregate(new List<int> { -1 }, (seen, move) =>
        {
            if (seen[^1] != move)
            {
                seen.Add(move);
            }

            return seen;
        });

    private protected static DrillPlan Exercise(string id = "x") =>
        new(id, WorkoutObjective.HighIntensityIntervalTraining, DrillExecutionMode.Conditioning,
            [new TechniqueCall("jumping-jacks", TechniqueCategory.Conditioning)], TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(20));

}

/// <summary>Tests the called-combination runtime's timing behavior through the shared virtual-clock harness.</summary>
[TestFixture]
public sealed class CalledCombinationTimingTests : CalledCombinationRuntimeTestBase
{
    /// <summary>Distinct called sequences used to predict transitions when the round repeats its authored drills.</summary>
    private enum CombinationVariant
    {
        SingleJab,
        JabCross,
        JabCrossLowKick,
    }

    [Test]
    public async Task ChangedCombinationAnnouncements_HaveOneEffectBeforeTheirFirstTechnique()
    {
        var rig = new ExecutionTestRig();
        rig.Player.EffectDuration = OriginalEffectDuration;
        var plan = Plan(18,
            Call("short", 1, WorkoutPlanFixtures.Jab()),
            Call("long", 1, WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()),
            Call("complex", 1, WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross(), WorkoutPlanFixtures.RearLowKick()),
            Call("after-complex", 1, WorkoutPlanFixtures.Jab()));
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit, TimeSpan.FromMilliseconds(10));

        var firstTechniques = rig.Plays("jab").ToArray();
        var crosses = rig.Plays("cross").ToArray();
        var kicks = rig.Plays("right-low-kick").ToArray();
        var effects = rig.Player.Effects.ToArray();
        var postComplexJabs = kicks.Length == 0 ? [] : firstTechniques.Where(jab => jab.Start > kicks[0].End!.Value).ToArray();
        CombinationVariant[] combinations =
        [CombinationVariant.SingleJab, CombinationVariant.JabCross, CombinationVariant.JabCrossLowKick, CombinationVariant.SingleJab];
        var changedStarts = new List<TimeSpan>();
        for (var index = 1; index < firstTechniques.Length; index++)
        {
            if (combinations[(index - 1) % combinations.Length] != combinations[index % combinations.Length])
            {
                changedStarts.Add(firstTechniques[index].Start);
            }
        }
        Assert.Multiple(() =>
        {
            Assert.That(firstTechniques, Has.Length.GreaterThanOrEqualTo(4), "the single, two-move, complex and post-complex combinations each start");
            Assert.That(crosses, Has.Length.GreaterThanOrEqualTo(2), "the two-move and complex combinations contain a cross");
            Assert.That(kicks, Is.Not.Empty, "the complex combination contains its third technique");
            Assert.That(postComplexJabs, Is.Not.Empty, "a new combination starts after the complex call");
            Assert.That(effects, Has.Length.EqualTo(changedStarts.Count), "only changes from the previous technique sequence get an effect");
            Assert.That(effects.Zip(changedStarts).All(pair => pair.First.End is { } end && end <= pair.Second), Is.True, "each transition effect finishes before the coach begins the changed combination");
            Assert.That(effects.Length == 0 || effects[0].Start >= firstTechniques[0].End, Is.True, "the first combination has no effect");
            Assert.That(kicks.Length == 0 || effects.Any(effect => effect.Start >= kicks[0].End!.Value && effect.End is { } effectEnd && effectEnd <= postComplexJabs[0].Start), Is.True, "the next combination after the complex call gets its own effect");
            Assert.That(rig.Player.OverlapDetected, Is.False);
        });
    }

    [Test]
    public async Task RepeatedFinisherCombination_DoesNotPlayAnEffectForItsFirstOrRepeatedAnnouncement()
    {
        var rig = new ExecutionTestRig();
        rig.Player.EffectDuration = OriginalEffectDuration;
        var plan = Plan(40, Finisher(1));
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit, TimeSpan.FromMilliseconds(10));

        Assert.Multiple(() =>
        {
            Assert.That(Starts(rig, "jab"), Has.Count.GreaterThan(1), "the finisher combination repeats during the round");
            Assert.That(rig.Player.Effects, Is.Empty, "the first combination and its repeated calls have no transition effect");
        });
    }

    [Test]
    public async Task PauseAfterChangedCombinationStarts_DoesNotReplayItsEffectWhenTheCallResumes()
    {
        var rig = new ExecutionTestRig();
        rig.Player.EffectDuration = OriginalEffectDuration;
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(15,
            Call("first", 1, WorkoutPlanFixtures.Jab()),
            Call("changed", 1, WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()))));

        var jabs = rig.Plays("jab").ToArray();
        while (!run.IsCompleted && (jabs.Length < 2 || jabs[1].End is not null))
        {
            await rig.Pump(TimeSpan.FromMilliseconds(10));
            jabs = rig.Plays("jab").ToArray();
        }

        Assert.That(jabs, Has.Length.GreaterThanOrEqualTo(2), "the changed combination begins before pausing");
        rig.Control.Handle(new PauseWorkoutCommand());
        await rig.Pump(TimeSpan.FromSeconds(1));
        rig.Control.Handle(new ResumeWorkoutCommand());
        while (!run.IsCompleted && rig.Plays("jab").Count() < 3)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(10));
        }

        Assert.That(rig.Plays("jab").Count(), Is.GreaterThanOrEqualTo(3), "the interrupted changed combination starts again after resume");
        rig.Control.Handle(new RequestStopCommand());
        rig.Control.Handle(new ConfirmStopCommand());
        await rig.PumpUntilDone(run, Limit, TimeSpan.FromMilliseconds(10));

        Assert.That(rig.Player.Effects, Has.Count.EqualTo(1), "the changed combination gets one effect before it starts and no effect when its interrupted call resumes");
    }

    [Test]
    public async Task EffectPlaybackFailure_DoesNotAbortTheCombination()
    {
        var rig = new ExecutionTestRig();
        rig.Player.EffectFailure = new InvalidOperationException("effect unavailable");
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(12,
            Call("first", 1, WorkoutPlanFixtures.Jab()),
            Call("changed", 1, WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross())))), Limit, TimeSpan.FromMilliseconds(10));

        Assert.Multiple(() =>
        {
            Assert.That(rig.Player.Effects, Is.Not.Empty, "the changed combination reached the effect player and exercised the failure");
            Assert.That(rig.Plays("cross"), Is.Not.Empty, "effect failure does not stop the changed combination from being spoken");
        });
    }

    [Category(ManualOnlyCategory)]
    [Test]
    public async Task NextCall_StartsAfterSpeechPlusPerformTime()
    {
        var rig = new ExecutionTestRig();
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(9, Call("a"), Call("b")))), Limit, TimeSpan.FromMilliseconds(10));

        var speed = PureSpeechSpeed.Commands(100);
        var jabClips = rig.Plays("jab").ToArray();
        var crossClips = rig.Plays("cross").ToArray();
        var firstJab = jabClips[0];
        var firstCross = crossClips[0];
        var nextJab = jabClips[1];
        var expectedClipDuration = TimeSpan.FromMilliseconds(Math.Ceiling(400 / speed));
        Assert.Multiple(() =>
        {
            Assert.That(jabClips.Length, Is.GreaterThanOrEqualTo(2), "the two planned calls are spoken");
            Assert.That(crossClips.Length, Is.EqualTo(jabClips.Length), "each call includes its second strike");
            Assert.That(firstJab.Speed, Is.EqualTo(speed));
            Assert.That(firstCross.Speed, Is.EqualTo(speed));
            Assert.That(firstJab.End!.Value - firstJab.Start, Is.EqualTo(expectedClipDuration).Within(TimeSpan.FromMilliseconds(10)), "the fake clock rounds the 400 ms recording duration at the actual speech speed");
            Assert.That(firstCross.Start, Is.GreaterThanOrEqualTo(firstJab.End.Value), "the recordings never overlap");
            Assert.That(firstCross.Start - firstJab.End.Value, Is.LessThanOrEqualTo(TimeSpan.FromMilliseconds(10)), "the next strike starts at the no-gap floor, within one fake-clock tick");
            Assert.That(nextJab.Start, Is.GreaterThanOrEqualTo(firstCross.End!.Value), "the next combination follows the complete prior call");
            Assert.That(nextJab.Start - firstCross.End.Value, Is.EqualTo(StrikeWait(Call("a"), 100)).Within(TimeSpan.FromMilliseconds(10)), "the athlete gets the typed strike sum after the last strike");
            Assert.That(rig.Player.OverlapDetected, Is.False, "no clips overlap");
        });
    }
    [Category(ManualOnlyCategory)]
    [Test]
    public async Task SavedCommandSpacing_IsHeardBetweenStrikes()
    {
        var rig = ExecutionTestRig.WithCommandSpacing(250);
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(9, Call("a", techniques: [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()])))), Limit, TimeSpan.FromMilliseconds(10));

        var jab = rig.Plays("jab").First();
        var cross = rig.Plays("cross").First();

        Assert.That(cross.Start - jab.End!.Value, Is.EqualTo(TimeSpan.FromMilliseconds(250)).Within(TimeSpan.FromMilliseconds(30)), "the requested pause is added after the first command finishes");
    }
    [Category(ManualOnlyCategory)]
    [Test]
    public async Task SavedCommandSpacing_AddsToTheIntervalBetweenIndividualCommands()
    {
        var rig = ExecutionTestRig.WithCommandSpacing(250);
        var drill = new DrillPlan("individual", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands,
            [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()], TimeSpan.FromSeconds(6), TimeSpan.FromSeconds(1));
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(8, drill))), Limit, TimeSpan.FromMilliseconds(10));

        var jab = rig.Plays("jab").Last();
        var cross = rig.Plays("cross").Last();
        var interval = PureCommandSchedule.ScaledInterval(TimeSpan.FromSeconds(1), 100);
        var duration = TimeSpan.FromMilliseconds(Math.Ceiling(400 / PureSpeechSpeed.Commands(100)));
        var expectedWait = interval + TimeSpan.FromMilliseconds(250) - duration;
        Assert.That(cross.Start - jab.End!.Value, Is.EqualTo(expectedWait).Within(TimeSpan.FromMilliseconds(30)), "the saved pause adds to the planned command interval");
    }
    [Test]
    public async Task LegacyStanceSwitch_IsNotPlayedAndDoesNotAbortFollowingCalls()
    {
        var rig = new ExecutionTestRig();
        var legacy = new DrillPlan("legacy", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [new TechniqueCall("switch-stance", TechniqueCategory.Footwork)],
            TimeSpan.FromSeconds(10), LegacyCommandInterval, performTime: ReferenceTimings.Lasting(3));
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(15, legacy, Call("next")))), Limit);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Player.Plays.Any(p => p.Key.Name == "switch-stance"), Is.False);
            Assert.That(Starts(rig, "jab"), Is.Not.Empty, "the following valid combination is still called");
            Assert.That(Starts(rig, "cross"), Is.Not.Empty, "the legacy-only drill does not block the rest of the round");
        });
    }
    [Test]
    public async Task LegacyStanceSwitchOnlyRound_CompletesWithoutRepeatingAnEmptyCall()
    {
        var rig = new ExecutionTestRig();
        var legacy = new DrillPlan("legacy", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [new TechniqueCall("switch-stance", TechniqueCategory.Footwork)],
            TimeSpan.FromSeconds(10), LegacyCommandInterval, performTime: ReferenceTimings.Lasting(3));

        var summary = await rig.PumpUntilDone(
            rig.Engine.Handle(new StartWorkoutCommand(Plan(15, legacy))),
            Limit);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Player.Plays.Any(p => p.Key.Name == "switch-stance"), Is.False);
            Assert.That(Starts(rig, "jab"), Is.Empty);
            Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(15).Within(Tolerance));
        });
    }
    [Test]
    public async Task FirstCombinationFitsInThreeSecondsWithoutAnEffect()
    {
        var rig = new ExecutionTestRig();
        rig.Player.EffectDuration = OriginalEffectDuration;
        var summary = await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(3, Call("a")))), Limit);

        Assert.Multiple(() =>
        {
            Assert.That(Starts(rig, "jab"), Is.Not.Empty, "the first combination fits when no effect is due");
            Assert.That(rig.Plays("cross"), Is.Not.Empty, "the complete first combination is spoken");
            Assert.That(rig.Player.Effects, Is.Empty, "the first combination has no effect even when the audio player has a nonzero effect duration");
            Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(3).Within(Tolerance), "the round keeps its length");
        });
    }

    [Test]
    public async Task ChangedCombinationWithTransitionEffectDoesNotStartPastRoundDeadline()
    {
        var rig = new ExecutionTestRig();
        rig.Player.EffectDuration = OriginalEffectDuration;
        var first = new DrillPlan("first", WorkoutObjective.SpeedAndPower, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Cross()], TimeSpan.FromSeconds(3), LegacyCommandInterval, performTime: ReferenceTimings.Lasting(2.4));
        var changed = new DrillPlan("changed", WorkoutObjective.SpeedAndPower, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Jab()], TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(500), performTime: ReferenceTimings.Lasting(0.1));
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(4, first, changed))), Limit, TimeSpan.FromMilliseconds(10));

        Assert.Multiple(() =>
        {
            Assert.That(Starts(rig, "cross"), Has.Count.EqualTo(1), "the first combination fits without a cue");
            Assert.That(rig.Plays("jab"), Is.Empty, "the changed combination's cue plus speech and perform time cannot fit");
            Assert.That(rig.Player.Effects, Is.Empty, "the cue is not queued when the changed combination cannot start");
        });
    }

    [Test]
    public async Task ShorterLaterCall_IsScheduledAfterEarlierCalls()
    {
        var rig = new ExecutionTestRig();
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(
            Plan(8, Call("a", 3), Call("b", 6), Call("c", 1, WorkoutPlanFixtures.RearLowKick())))), Limit);

        Assert.Multiple(() =>
        {
            Assert.That(Starts(rig, "jab"), Has.Count.EqualTo(4), "the earlier authored jab/cross calls repeat only while their planned interval fits");
            Assert.That(Starts(rig, "right-low-kick"), Has.Count.EqualTo(1), "the later short combination remains reachable after the long call");
            Assert.That(Starts(rig, "right-low-kick").First(), Is.GreaterThan(Starts(rig, "jab").First()), "the later short combination cannot jump ahead of the long one");
        });
    }
    [Test]
    public async Task ReplayRunsTheShortLaterCallOnlyWhileItFits()
    {
        var rig = new ExecutionTestRig();
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(
            Plan(11, Call("a", 1), Call("b", 5), Call("c", 0.5, WorkoutPlanFixtures.RearLowKick())))), Limit);

        Assert.That(Starts(rig, "right-low-kick"), Has.Count.EqualTo(2), "the short third call repeats only while it still fits");
        Assert.That(Starts(rig, "right-low-kick").Min(), Is.GreaterThan(Starts(rig, "jab").Min()));
    }
    [Test]
    public async Task IncompleteInitialFlow_DoesNotRestartEarlierCallsInARoundWithoutAFinisher()
    {
        var rig = new ExecutionTestRig();
        var plan = Plan(7, Call("a", 1, WorkoutPlanFixtures.RearLowKick()), LongCall("b"));
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);

        Assert.That(Starts(rig, "right-low-kick"), Has.Count.EqualTo(1), $"the first call is not replayed when the long second call never fits: {string.Join(", ", Starts(rig, "right-low-kick"))}");
    }
    [Category(ManualOnlyCategory)]
    [Test]
    public async Task IncompleteInitialFlow_KeepsConditioningAndFinisherWithoutRestartingEarlierCalls()
    {
        var rig = new ExecutionTestRig();
        var plan = Plan(58, Call("a", 1, WorkoutPlanFixtures.RearLowKick()), LongCall("b"), Exercise(), Finisher());
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit);

        var exercise = Starts(rig, "jumping-jacks").Single();
        var finisher = Starts(rig, "finisher").Single();
        Assert.Multiple(() =>
        {
            Assert.That(Starts(rig, "right-low-kick").Count(start => start < exercise), Is.EqualTo(1), "the initial short call runs once before conditioning");
            Assert.That(Starts(rig, "right-low-kick").Count(start => start > exercise && start < finisher), Is.Zero, "incomplete progression is not replayed after conditioning");
            Assert.That(Starts(rig, "jumping-jacks"), Has.Count.EqualTo(1), "the reserved conditioning exercise still runs");
            Assert.That(Starts(rig, "finisher"), Has.Count.EqualTo(1), "the finisher still starts at its scheduled time");
        });
    }

    private static DrillPlan LongCall(string id) => Call(id, 3,
        WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross(), WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross(),
        WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross(), WorkoutPlanFixtures.Jab());
    [Test]
    public async Task Finisher_StartsThirtySecondsBeforeRoundEnd()
    {
        var rig = new ExecutionTestRig();
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(40, Call("a"), Finisher()))), Limit);

        var roundStart = RoundOpening(rig);
        var kicks = Starts(rig, "right-low-kick");
        var last = rig.Player.Plays.Where(p => p.Key.Category == AudioFragmentCategory.Technique).Last();
        Assert.Multiple(() =>
        {
            // The coach announces the finisher at its start; the kick follows the two announcement clips and their cue handover.
            Assert.That(Starts(rig, "finisher")[0] - roundStart, Is.EqualTo(10).Within(Tolerance));
            Assert.That(kicks[0] - Starts(rig, "finisher")[0], Is.EqualTo(1.566).Within(Tolerance));
            Assert.That(kicks, Has.Count.GreaterThanOrEqualTo(3), "the finisher repeats");
            Assert.That(last.End!.Value.TotalSeconds - roundStart, Is.LessThan(40));
        });
    }
    [Test]
    public async Task Pause_RepeatsInterruptedCall()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(8, Call("a"), Call("b"))));
        while (Starts(rig, "jab").Count == 0)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        rig.Control.Handle(new PauseWorkoutCommand());
        await rig.Pump(TimeSpan.FromSeconds(5));
        rig.Control.Handle(new ResumeWorkoutCommand());
        await rig.PumpUntilDone(run, Limit);

        var jabs = Starts(rig, "jab");
        Assert.Multiple(() =>
        {
            Assert.That(jabs, Has.Count.EqualTo(6), "six announced jabs are produced across the complete calls");
            Assert.That(jabs[2] - jabs[1], Is.EqualTo(0.7 + StrikeWait(Call("a"), 100).TotalSeconds).Within(Tolerance), "the repeated call gets its full strike time");
        });
    }
    // The stored legacy command interval is ignored, while pace changes still apply to the following complete call.
    [Category(ManualOnlyCategory)]
    [TestCase(PaceDirection.Faster, 140)]
    [TestCase(PaceDirection.Slower, 60)]
    public async Task APaceChange_KeepsCombinationMovesTogetherAndScalesPerformTime(PaceDirection direction, int pace)
    {
        var rig = new ExecutionTestRig();
        DrillPlan Slow(string id) => new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()], TimeSpan.FromSeconds(10), ReferenceTimings.MovePauseHeardAs(2240), performTime: ReferenceTimings.Lasting(1.5));
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(20, Slow("a"), Slow("b"))));
        var activeStartedAt = await AdjustPaceDuringFirstJabAsync(rig, direction, run);
        var summary = await rig.PumpUntilDone(run, Limit, TimeSpan.FromMilliseconds(50));

        var jabs = rig.Plays("jab").ToArray();
        var crosses = rig.Plays("cross").ToArray();
        var activeJab = jabs[0];
        var activeCross = crosses[0];
        var followingJab = jabs[1];
        var followingCross = crosses[1];
        var scaledPerform = StrikeWait(Slow("a"), pace);
        var paceCueName = direction == PaceDirection.Faster ? "speeding-up" : "slowing-down";
        var paceCueEnd = rig.Plays(paceCueName).Single().End!.Value;
        var earliestAfterPaceCue = paceCueEnd + TimeSpan.FromMilliseconds(150);
        var expectedNextJab = activeCross.End!.Value + scaledPerform;
        if (earliestAfterPaceCue > expectedNextJab)
        {
            expectedNextJab = earliestAfterPaceCue;
        }
        Assert.Multiple(() =>
        {
            Assert.That(activeJab.Start, Is.EqualTo(activeStartedAt));
            Assert.That(activeJab.Speed, Is.EqualTo(PureSpeechSpeed.Commands(100)), "the active call keeps the speed it started with");
            Assert.That(activeCross.Speed, Is.EqualTo(PureSpeechSpeed.Commands(100)), "the active call's next strike keeps its original speed after pace taps");
            Assert.That(activeCross.Start, Is.GreaterThanOrEqualTo(activeJab.End!.Value), "the active call's strikes never overlap");
            Assert.That(activeCross.Start - activeJab.End.Value, Is.LessThanOrEqualTo(TimeSpan.FromMilliseconds(10)), "the active call uses the no-gap floor");
            Assert.That(followingJab.Speed, Is.EqualTo(PureSpeechSpeed.Commands(pace)), "the immediate next call uses the adjusted pace");
            Assert.That(followingCross.Speed, Is.EqualTo(PureSpeechSpeed.Commands(pace)), "the immediate next call keeps one pace across both strikes");
            Assert.That(followingJab.Start, Is.GreaterThanOrEqualTo(activeCross.End!.Value), "the next call starts after the active combination ends");
            Assert.That(followingCross.Start, Is.GreaterThanOrEqualTo(followingJab.End!.Value), "the following combination never overlaps its jab recording");
            Assert.That(followingCross.Start - followingJab.End!.Value, Is.LessThanOrEqualTo(TimeSpan.FromMilliseconds(10)), "the following call uses the no-gap floor");
            Assert.That(followingJab.Start, Is.EqualTo(expectedNextJab).Within(TimeSpan.FromMilliseconds(100)),
                "the next call starts after the pace-scaled performance interval and the pace confirmation");
            Assert.That(rig.Player.OverlapDetected, Is.False, "the adjusted calls never overlap any recording");
            Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(20).Within(Tolerance));
        });
    }
}


/// <summary>Tests the called-combination runtime's speech behavior through the shared virtual-clock harness.</summary>
[TestFixture]
public sealed class CalledCombinationSpeechTests : CalledCombinationRuntimeTestBase
{
    [Test]
    public async Task AfterFaster_TheCalledMovesAreSpokenFaster_ButTheCoachIsNot()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(30, Call("a"), Call("b"))));
        while (Starts(rig, "jab").Count == 0)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        await rig.PumpUntilDone(run, Limit);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Plays("jab").First().Speed, Is.EqualTo(1.3));
            Assert.That(rig.Plays("jab").Last().Speed, Is.EqualTo(1.35));
            Assert.That(rig.Plays("speeding-up").Single().Speed, Is.EqualTo(1));
        });
    }
    [Test]
    public async Task AfterFaster_TheCommandsOfATimedDrillAreSpokenFaster()
    {
        var rig = new ExecutionTestRig();
        var drill = new DrillPlan("x", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, [WorkoutPlanFixtures.Jab()], TimeSpan.FromSeconds(12), ReferenceTimings.Lasting(1));
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(20, drill)));
        while (Starts(rig, "jab").Count == 0)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster));
        await rig.PumpUntilDone(run, Limit);

        Assert.That(rig.Plays("jab").Last().Speed, Is.EqualTo(1.35));
    }
    [Test]
    public async Task CallHeldBackByOtherSpeechUntilItCannotFinish_IsNotStarted()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(10, Call("a"), Call("b"))));
        while (Starts(rig, "jab").Count == 0)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        // Queue the long high-priority cue during the first call, before the shorter strike-derived interval can make the next call due.
        var jab = new AudioFragmentKey(AudioFragmentCategory.Technique, "right-low-kick");
        _ = rig.Audio.Handle(new EnqueueAudioCueCommand([jab, jab, jab, jab, jab, jab, jab, jab, jab, jab, jab, jab, jab, jab, jab, jab, jab, jab, jab, jab], AudioCuePriority.High), CancellationToken.None);
        await rig.PumpUntilDone(run, Limit);

        Assert.That(Starts(rig, "jab"), Has.Count.EqualTo(1), "the queued speech prevents the later call from starting");
    }
    [Test]
    public async Task TimedDrillBeforeTheFinisher_IsCutAtTheFinisherStart()
    {
        var rig = new ExecutionTestRig();
        var exercise = new DrillPlan("x", WorkoutObjective.Technique, DrillExecutionMode.Conditioning, [WorkoutPlanFixtures.Jab()], TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(1));
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(40, Call("a"), exercise, Finisher()))), Limit);

        Assert.That(Starts(rig, "finisher")[0] - RoundOpening(rig), Is.EqualTo(10).Within(Tolerance));
    }
    [Test]
    public async Task CheckpointWhileWaitingForTheFinisher_PointsAtTheFinisher()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(40, Call("a"), Finisher())));
        while (Starts(rig, "jab").Count == 0)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        await rig.Pump(TimeSpan.FromSeconds(7));
        rig.Control.Handle(new PauseWorkoutCommand());
        await ExecutionTestRig.Settle();

        Assert.That(rig.Checkpoints.Stored!.DrillIndex, Is.EqualTo(1));
        rig.Control.Handle(new ResumeWorkoutCommand());
        await rig.PumpUntilDone(run, Limit);
        Assert.That(Starts(rig, "right-low-kick"), Has.Count.GreaterThanOrEqualTo(3));
    }

}


/// <summary>Tests the called-combination runtime's snapshot behavior through the shared virtual-clock harness.</summary>
[TestFixture]
public sealed class CalledCombinationSnapshotTests : CalledCombinationRuntimeTestBase
{
    [Test]
    public async Task Snapshot_FollowsTheSpokenMove()
    {
        var rig = new ExecutionTestRig();

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(9, Call("a"), Call("b", 3, WorkoutPlanFixtures.RearLowKick())))), Limit);

        Assert.That(SpokenMoves(rig).Take(6), Is.EqualTo(new[] { -1, 0, 1, -1, 0, -1 }));
    }
    [Test]
    public async Task InlineMoveSnapshot_IsPublishedOutsideTheWorkoutLock()
    {
        var rig = new ExecutionTestRig();
        var inlinePublication = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<bool>? pauseCommand = null;
        var pauseStarted = 0;
        rig.Engine.SnapshotChanged += (_, snapshot) =>
        {
            if (snapshot.DrillIndex != 1 || snapshot.SpokenMove < 0 || Interlocked.Exchange(ref pauseStarted, 1) != 0)
            {
                return;
            }

            pauseCommand = Task.Run(() => rig.Control.Handle(new PauseWorkoutCommand()));
            var completedWhilePublishing = pauseCommand.Wait(TimeSpan.FromSeconds(2));
            inlinePublication.TrySetResult(completedWhilePublishing && pauseCommand.Result);
        };

        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(30, Call("a"), Call("b"))));
        while (!inlinePublication.Task.IsCompleted && !run.IsCompleted)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        Assert.That(inlinePublication.Task.IsCompleted, Is.True, "the second call emits an inline fragment snapshot");
        Assert.That(await inlinePublication.Task, Is.True, "another thread can take the workout lock during snapshot publication");
        Assert.That(await pauseCommand!, Is.True, "the concurrent pause was accepted");
        rig.Control.Handle(new ResumeWorkoutCommand());
        await rig.PumpUntilDone(run, Limit);
    }
    [Test]
    public async Task Snapshot_NamesTheMoveBeingSaidAndAdvancesDuringTheShortPauseBeforeTheNext()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(20, Call("a", 3))));
        while (Starts(rig, "jab").Count == 0)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        await rig.Pump(TimeSpan.FromMilliseconds(500));
        Assert.That(rig.Engine.Snapshot!.SpokenMove, Is.EqualTo(1), "the following strike is called after the short natural handover");
        await rig.PumpUntilDone(run, Limit);
    }
    [Test]
    public async Task Snapshot_HasNoSpokenMoveAfterTheCall()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(20, Call("a", 5))));
        while (Starts(rig, "cross").Count == 0)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        await rig.Pump(TimeSpan.FromMilliseconds(500));
        Assert.That(rig.Engine.Snapshot!.SpokenMove, Is.EqualTo(-1));
        await rig.PumpUntilDone(run, Limit);
    }
    [Test]
    public async Task Snapshot_HasNoSpokenMoveWhilePausedAndStartsOverAfterwards()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(7, Call("a"))));
        while (Starts(rig, "cross").Count == 0)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        rig.Control.Handle(new PauseWorkoutCommand());
        await ExecutionTestRig.Settle();
        Assert.That(rig.Engine.Snapshot!.SpokenMove, Is.EqualTo(-1));
        rig.Control.Handle(new ResumeWorkoutCommand());
        await rig.PumpUntilDone(run, Limit);

        Assert.That(SpokenMoves(rig).Take(7), Is.EqualTo(new[] { -1, 0, 1, -1, 0, 1, -1 }));
    }
    [Test]
    public async Task Snapshot_FollowsTheSpokenMoveWhenTheNextCallWaitsBehindQueuedSpeech()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(30, Call("a"), Call("b"))));
        while (Starts(rig, "cross").Count == 0)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        await rig.Pump(TimeSpan.FromSeconds(2));
        var interruption = Enumerable.Repeat(
            new AudioFragmentKey(AudioFragmentCategory.Technique, "right-low-kick"), 16).ToArray();
        _ = rig.Audio.Handle(new EnqueueAudioCueCommand(interruption, AudioCuePriority.High), CancellationToken.None);
        await rig.PumpUntilDone(run, Limit);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Plays("right-low-kick").Count(), Is.EqualTo(16), "the higher-priority cue is played while the call waits");
            Assert.That(Starts(rig, "jab").Any(start => start >= rig.Plays("right-low-kick").Last().End!.Value.TotalSeconds), Is.True,
                "a later called combination starts after the queued cue finishes");
            Assert.That(SpokenMoves(rig).Take(7), Is.EqualTo(new[] { -1, 0, 1, -1, 0, 1, -1 }));
        });
    }

}


/// <summary>Tests the called-combination runtime's exercise behavior through the shared virtual-clock harness.</summary>
[TestFixture]
public sealed class CalledCombinationExerciseTests : CalledCombinationRuntimeTestBase
{
    [Category(ManualOnlyCategory)]
    [Test]
    public async Task ACallThatWouldEatIntoALaterExercise_GivesWayToIt()
    {
        var rig = new ExecutionTestRig();
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(59, Call("a", 5), Call("b", 5), Exercise(), Finisher()))), Limit);

        var exercise = Starts(rig, "jumping-jacks").Single();
        var finisher = Starts(rig, "finisher").Single();
        Assert.Multiple(() =>
        {
            Assert.That(rig.Plays("cross").Where(play => play.Start.TotalSeconds < exercise).All(play => play.End <= TimeSpan.FromSeconds(exercise)),
                Is.True, "every strike before the reserved exercise finishes before it");
            Assert.That(finisher - exercise, Is.GreaterThanOrEqualTo(20.8 - Tolerance), "announcement and all twenty seconds");
            Assert.That(Starts(rig, "ten-seconds-left").Count(start => start > exercise && start < finisher), Is.EqualTo(1));
        });
    }
    [Test]
    public async Task ARoundWithoutAFinisher_AlsoLeavesItsExerciseAllItsTime()
    {
        var rig = new ExecutionTestRig();
        var summary = await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(29, Call("a", 5), Call("b", 5), Exercise()))), Limit);

        var exercise = Starts(rig, "jumping-jacks").Single();
        Assert.Multiple(() =>
        {
            Assert.That(rig.Plays("cross").Where(play => play.Start.TotalSeconds < exercise).All(play => play.End <= TimeSpan.FromSeconds(exercise)),
                Is.True, "every strike before the exercise finishes before it");
            Assert.That(Starts(rig, "ten-seconds-left"), Is.EqualTo(new[] { 19.0 }).Within(1),
                "the round says it before the exercise is over, so the exercise does not say it too");
            Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(29).Within(Tolerance));
        });
    }
    [Test]
    public async Task AnExerciseOverBeforeTheRoundsTimeCall_KeepsItsOwnCountdown()
    {
        var rig = new ExecutionTestRig();
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(45, Exercise(), Call("a", 5)))), Limit);

        var calls = Starts(rig, "ten-seconds-left");
        Assert.Multiple(() =>
        {
            Assert.That(calls, Has.Count.EqualTo(2), "the exercise's countdown and, well after it, the round's time call");
            Assert.That(calls.Last(), Is.EqualTo(35).Within(1), "ten seconds before the end, as soon as the voice is free");
        });
    }
    [Test]
    public async Task AnExerciseWithRoomReservedForIt_IsStillCalled_WhenTheMeasuredVoiceDelayGrowsDuringTheRound()
    {
        // The room is reserved while the assumed delay still applies; the slow recordings are measured only afterwards.
        var rig = new ExecutionTestRig();
        rig.Player.ExtraTime = TimeSpan.FromSeconds(1.5);

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(34, Call("a", 5), Exercise()))), Limit);

        Assert.Multiple(() =>
        {
            Assert.That(Starts(rig, "jab"), Has.Count.EqualTo(1));
            Assert.That(Starts(rig, "jumping-jacks"), Has.Count.EqualTo(1));
        });
    }
    [Test]
    public async Task AnExerciseThatCannotRunInFullBeforeTheFinisher_IsLeftOut()
    {
        var rig = new ExecutionTestRig();
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(50, Exercise(), Finisher()))), Limit);

        Assert.That(Starts(rig, "jumping-jacks"), Is.Empty);
    }
    public async Task Skip_ClearsTheSpokenMoveAtOnce()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(20, Call("a"), Call("b"))));
        while (Starts(rig, "jab").Count == 0)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        Assert.That(rig.Control.Handle(new SkipSegmentCommand()), Is.True);

        Assert.That(rig.Engine.Snapshot!.SpokenMove, Is.EqualTo(-1), "the voice was cut off");
        await rig.PumpUntilDone(run, Limit);
    }
    [Test]
    public async Task SkippingTheWarmUp_ClearsTheSpokenMoveAtOnce()
    {
        var rig = new ExecutionTestRig();
        var warmUp = WorkoutPlanFixtures.Round("warm-up", 10, 0, Call("warm-up-call"));
        var mainRound = WorkoutPlanFixtures.Round("r1", 20, 0, Call("main-call"));
        var plan = WorkoutPlanFixtures.Workout([mainRound], warmUp);
        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));
        while (Starts(rig, "cross").Count == 0)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        Assert.That(rig.Engine.Snapshot!.BlockKind, Is.EqualTo(Ccw.Sports.BoxingTrainer.Primitives.Features.Execution.WorkoutBlockKind.WarmUp));
        Assert.That(rig.Control.Handle(new SkipSegmentCommand()), Is.True);
        Assert.That(rig.Engine.Snapshot!.SpokenMove, Is.EqualTo(-1), "skipping the warm-up cuts off the spoken move");
        await rig.PumpUntilDone(run, Limit);
    }
    [Test]
    public async Task ARoundThatRunsOutOfCombinations_CallsThemAgainUntilItsEnd()
    {
        var rig = new ExecutionTestRig();

        var summary = await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(40, Call("a"), Call("b", 3, WorkoutPlanFixtures.RearLowKick())))), Limit);

        var jabs = Starts(rig, "jab");
        var kicks = Starts(rig, "right-low-kick");
        Assert.Multiple(() =>
        {
            Assert.That(kicks, Has.Count.GreaterThan(2), "both combinations come round again");
            Assert.That(jabs.Zip(kicks).All(pair => pair.First < pair.Second), Is.True, "in their order");
            Assert.That(kicks[^1], Is.GreaterThan(40 - 10), "no unplanned silence at the end");
            Assert.That(summary.TrainingElapsed.TotalSeconds, Is.EqualTo(40).Within(Tolerance), "the round keeps its length");
        });
    }

}


/// <summary>Verifies called-combination finisher timing on the virtual-clock execution engine.</summary>
[TestFixture]
public sealed class CalledCombinationFirstFinisherTests : CalledCombinationRuntimeTestBase
{
    [Test]
    public async Task FirstFinisherCall_AllowsTheTimeOfItsRoundsIntensity()
    {
        var rig = ExecutionTestRig.WithPerformanceTime(150);
        var workout = FirstFinisherWorkout.Create(out _);
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(workout)), Limit);

        var jabs = Starts(rig, "jab");
        var fullFirstPerform = CallTiming.Perform([TechniqueCatalog.Default.Get("jab"), TechniqueCatalog.Default.Get("cross")], SkillLevel.Beginner,
            1, memorised: false);
        var adjustedFirstPerform = PureCommandSchedule.ScaledInterval(TimeSpan.FromMilliseconds(fullFirstPerform.TotalMilliseconds * 1.5), 100);
        var speech = TimeSpan.FromMilliseconds(2 * Math.Ceiling(400 / PureSpeechSpeed.Commands(100)));
        Assert.That(jabs[1] - jabs[0], Is.EqualTo((speech + adjustedFirstPerform).TotalSeconds).Within(0.1));
    }
}


/// <summary>Verifies that the execution engine leaves the longer pause of a power call.</summary>
[TestFixture]
public sealed class CalledCombinationPowerPauseTests : CalledCombinationRuntimeTestBase
{
    [Test]
    public async Task APowerCall_IsFollowedByItsWholePerformTime()
    {
        DrillPlan Power(string id) => new(id, WorkoutObjective.SpeedAndPower, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()], TimeSpan.FromSeconds(20), LegacyCommandInterval, performTime: ReferenceTimings.Lasting(5));
        var rig = ExecutionTestRig.WithPerformanceTime(150);

        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(Plan(20, Power("a")))), Limit);

        var firstCross = rig.Plays("cross").First();
        var nextJab = rig.Plays("jab").Skip(1).First();
        var recoveryGap = nextJab.Start - firstCross.End!.Value;
        Assert.Multiple(() =>
        {
            Assert.That(recoveryGap, Is.GreaterThanOrEqualTo(PureCommandSchedule.LongestPowerSilence - TimeSpan.FromMilliseconds(100)),
                "the power-recovery floor is at least the established six-second limit");
            Assert.That(recoveryGap, Is.LessThanOrEqualTo(PureCommandSchedule.LongestPowerSilence + TimeSpan.FromMilliseconds(250)),
                "only the bounded queued-cue handover can extend the recovery gap");
        });
    }
}

/// <summary>Verifies called-combination slow-pace wait on the virtual-clock execution engine.</summary>
[TestFixture]
public sealed class CalledCombinationSlowPaceTests : CalledCombinationRuntimeTestBase
{
    [Category(ManualOnlyCategory)]
    [Test]
    public async Task HoweverSlowThePace_TheWaitAfterACallUsesTheCombinationCap()
    {
        var rig = new ExecutionTestRig();
        var run = rig.Engine.Handle(new StartWorkoutCommand(Plan(60, Call("a", 10), Call("b", 10))));
        while (rig.Engine.Snapshot?.State != WorkoutExecutionState.Active)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        for (var step = 0; step < 4; step++)
        {
            rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Slower));
        }

        await rig.PumpUntilDone(run, Limit);

        var callGapsWithoutCoachSpeech = CalledCombinationGapAnalysis.WithoutCoachSpeech(rig);
        Assert.That(callGapsWithoutCoachSpeech, Is.Not.Empty, "at least one perform interval is free of intervening coach lines");
        Assert.That(callGapsWithoutCoachSpeech, Has.All.EqualTo(StrikeWait(Call("a", 10), 20)).Within(TimeSpan.FromMilliseconds(200)),
            "the pace scales the typed combination interval up to the six-second combination cap");
    }
}

/// <summary>Builds the short finisher scenario and computes its nominal technique duration.</summary>
internal static class FirstFinisherWorkout
{
    /// <summary>Creates a two strike finisher and returns the expected nominal duration of its move.</summary>
    public static WorkoutPlan Create(out double perform)
    {
        var finisher = new DrillPlan("finisher", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()], TimeSpan.FromSeconds(30),
            ReferenceTimings.MovePauseHeardAs(460), isFinisher: true, performTime: ReferenceTimings.Lasting(0.5));
        var round = new RoundPlan("r1", WorkoutObjective.Technique, TimeSpan.FromSeconds(40), [finisher], 1, TimeSpan.Zero);
        var moves = finisher.Techniques.Select(t => TechniqueCatalog.Default.Get(t.TechniqueId)).ToList();
        perform = CallTiming.AtNominalPace(CallTiming.Perform(moves, SkillLevel.Beginner, 1, memorised: false)).TotalSeconds;
        return new WorkoutPlan("w1", CombatSport.Boxing, "standard", WorkoutObjective.Technique,
            SkillLevel.Beginner, TrainingMode.Shadowboxing, 10, [round]);
    }
}

/// <summary>Extracts perform intervals that contain no coach speech from recorded playback.</summary>
internal static class CalledCombinationGapAnalysis
{
    /// <summary>Returns gaps between called combinations with no non-technique audio in between.</summary>
    public static TimeSpan[] WithoutCoachSpeech(ExecutionTestRig rig) => rig.Plays("cross").Skip(1)
        .Zip(rig.Plays("jab").Skip(2), (said, next) => (End: said.End!.Value, NextStart: next.Start))
        .Where(gap => !rig.Player.Plays.Any(p => p.Key.Category != AudioFragmentCategory.Technique && p.Start >= gap.End && p.End <= gap.NextStart))
        .Select(gap => gap.NextStart - gap.End)
        .ToArray();
}
