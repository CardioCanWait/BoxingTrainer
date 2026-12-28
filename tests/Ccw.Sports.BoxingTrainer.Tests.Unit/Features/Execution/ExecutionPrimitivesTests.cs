using Ccw.Sports.BoxingTrainer.Domain.Generation;
using NUnit.Framework;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Tests of the pure execution building blocks: state machine, pace ladder, command schedule, cue plan, timeline and checkpoint.</summary>
[TestFixture]
public sealed class ExecutionPrimitivesTests
{
    private static readonly WorkoutExecutionState[] All = Enum.GetValues<WorkoutExecutionState>();

    [TestCase(100, 5)]
    [TestCase(200, 2.5)]
    [TestCase(50, 6)]
    public void CombinationPerformWait_OfAPowerCallFollowsThePaceUpToSixSeconds(int pace, double seconds) =>
        Assert.That(PureCommandSchedule.CombinationPerformWait(TimeSpan.FromSeconds(5 * CallTiming.NominalSpeedUp), pace, WorkoutObjective.SpeedAndPower),
            Is.EqualTo(TimeSpan.FromSeconds(seconds)));

    [TestCase(WorkoutExecutionState.Preparing, ExecutionTrigger.Begin, WorkoutExecutionState.Active)]
    [TestCase(WorkoutExecutionState.Preparing, ExecutionTrigger.Pause, WorkoutExecutionState.Paused)]
    [TestCase(WorkoutExecutionState.Active, ExecutionTrigger.Pause, WorkoutExecutionState.Paused)]
    [TestCase(WorkoutExecutionState.Resting, ExecutionTrigger.Pause, WorkoutExecutionState.Paused)]
    [TestCase(WorkoutExecutionState.Active, ExecutionTrigger.StartRest, WorkoutExecutionState.Resting)]
    [TestCase(WorkoutExecutionState.Resting, ExecutionTrigger.EndRest, WorkoutExecutionState.Active)]
    [TestCase(WorkoutExecutionState.Active, ExecutionTrigger.Finish, WorkoutExecutionState.Completed)]
    [TestCase(WorkoutExecutionState.Resting, ExecutionTrigger.Finish, WorkoutExecutionState.Completed)]
    [TestCase(WorkoutExecutionState.Preparing, ExecutionTrigger.Interrupt, WorkoutExecutionState.Interrupted)]
    [TestCase(WorkoutExecutionState.Active, ExecutionTrigger.Interrupt, WorkoutExecutionState.Interrupted)]
    [TestCase(WorkoutExecutionState.Paused, ExecutionTrigger.Interrupt, WorkoutExecutionState.Interrupted)]
    [TestCase(WorkoutExecutionState.Resting, ExecutionTrigger.Interrupt, WorkoutExecutionState.Interrupted)]
    public void StateMachine_AllowsLegalMoves(WorkoutExecutionState from, ExecutionTrigger trigger, WorkoutExecutionState expected)
    {
        Assert.That(PureExecutionStateMachine.TryApply(from, trigger, null, out var next), Is.True);
        Assert.That(next, Is.EqualTo(expected));
    }

    [TestCase(WorkoutExecutionState.Preparing)]
    [TestCase(WorkoutExecutionState.Active)]
    [TestCase(WorkoutExecutionState.Resting)]
    public void StateMachine_ResumeReturnsToPausedState(WorkoutExecutionState pausedFrom)
    {
        Assert.That(PureExecutionStateMachine.TryApply(WorkoutExecutionState.Paused, ExecutionTrigger.Resume, pausedFrom, out var next), Is.True);
        Assert.That(next, Is.EqualTo(pausedFrom));
    }

    [TestCase(null)]
    [TestCase(WorkoutExecutionState.Paused)]
    [TestCase(WorkoutExecutionState.Completed)]
    public void StateMachine_ResumeWithoutValidOriginIsRefused(WorkoutExecutionState? pausedFrom)
    {
        Assert.That(PureExecutionStateMachine.TryApply(WorkoutExecutionState.Paused, ExecutionTrigger.Resume, pausedFrom, out var next), Is.False);
        Assert.That(next, Is.EqualTo(WorkoutExecutionState.Paused));
    }

    [Test]
    public void StateMachine_TerminalStatesAcceptNothing()
    {
        foreach (var terminal in All.Where(PureExecutionStateMachine.IsTerminal))
        {
            foreach (var trigger in Enum.GetValues<ExecutionTrigger>())
            {
                Assert.That(PureExecutionStateMachine.TryApply(terminal, trigger, WorkoutExecutionState.Active, out var next), Is.False, $"{terminal}+{trigger}");
                Assert.That(next, Is.EqualTo(terminal));
            }
        }

        Assert.That(All.Count(PureExecutionStateMachine.IsTerminal), Is.EqualTo(2));
    }

    [Test]
    public void StateMachine_RefusesOtherMoves()
    {
        Assert.That(PureExecutionStateMachine.TryApply(WorkoutExecutionState.Active, ExecutionTrigger.Resume, WorkoutExecutionState.Active, out _), Is.False);
        Assert.That(PureExecutionStateMachine.TryApply(WorkoutExecutionState.Paused, ExecutionTrigger.StartRest, null, out _), Is.False);
        Assert.That(PureExecutionStateMachine.TryApply(WorkoutExecutionState.Paused, ExecutionTrigger.Pause, null, out _), Is.False);
        Assert.That(PureExecutionStateMachine.TryApply(WorkoutExecutionState.Preparing, ExecutionTrigger.StartRest, null, out _), Is.False);
        Assert.That(PureExecutionStateMachine.TryApply(WorkoutExecutionState.Paused, ExecutionTrigger.Finish, null, out _), Is.False);
    }

    [TestCase(100, 120, 80)]
    [TestCase(90, 110, 70)]
    [TestCase(286, 306, 266)]
    [TestCase(1000, 1020, 980)]
    [TestCase(40, 60, 20)]
    public void PaceLadder_AddsOrTakesAwayTwoTenthsFromAnyPace(int from, int faster, int slower)
    {
        PurePaceLadder.TryStep(from, PaceDirection.Faster, out var up);
        PurePaceLadder.TryStep(from, PaceDirection.Slower, out var down);
        Assert.That((up, down), Is.EqualTo((faster, slower)));
    }

    [TestCase(20)]
    [TestCase(30)]
    public void PaceLadder_CannotGoBelowTheSlowestPace(int from)
    {
        Assert.That(PurePaceLadder.TryStep(from, PaceDirection.Slower, out var pace), Is.False);
        Assert.That(pace, Is.EqualTo(from));
    }

    [Test]
    public void PaceLadder_SlowerUndoesFasterExactly()
    {
        for (var start = PaceAdjustment.MinPacePercent; start <= 2000; start += 5)
        {
            PurePaceLadder.TryStep(start, PaceDirection.Faster, out var up);
            PurePaceLadder.TryStep(up, PaceDirection.Slower, out var back);
            Assert.That(back, Is.EqualTo(start));
        }
    }

    [Test]
    public void PaceLadder_RejectsInvalidInput()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PurePaceLadder.TryStep(10, PaceDirection.Faster, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => PurePaceLadder.TryStep(100, (PaceDirection)9, out _));
    }

    [TestCase(2000, 100, 699)]
    [TestCase(2000, int.MaxValue, 1)]
    [TestCase(2000, 200, 350)]
    [TestCase(2000, 50, 1399)]
    [TestCase(1000, 125, 280)]
    [TestCase(0, 150, 0)]
    public void Schedule_ScalesInterval(int plannedMs, int pace, int expectedMs) =>
        Assert.That(PureCommandSchedule.ScaledInterval(TimeSpan.FromMilliseconds(plannedMs), pace), Is.EqualTo(TimeSpan.FromMilliseconds(expectedMs)));

    [Test]
    public void Schedule_NextDueIsStartPlusIntervalButNeverBeforeCommandEnd()
    {
        var start = TimeSpan.FromSeconds(10);
        Assert.That(PureCommandSchedule.NextDue(start, start + TimeSpan.FromMilliseconds(500), ReferenceTimings.Lasting(2), 100), Is.EqualTo(TimeSpan.FromSeconds(12)));
        // Faster pace halves the gap, but a long command is not cut short.
        Assert.That(PureCommandSchedule.NextDue(start, start + TimeSpan.FromMilliseconds(1500), ReferenceTimings.Lasting(2), 200), Is.EqualTo(TimeSpan.FromMilliseconds(11_500)));
        Assert.That(PureCommandSchedule.NextDue(start, start + TimeSpan.FromMilliseconds(600), ReferenceTimings.Lasting(2), 200), Is.EqualTo(TimeSpan.FromSeconds(11)));
        Assert.Throws<ArgumentException>(() => PureCommandSchedule.NextDue(start, start - TimeSpan.FromMilliseconds(1), ReferenceTimings.Lasting(2), 100));
    }

    [Test]
    public void Schedule_RejectsInvalidArgumentsAndChecksSegmentEnd()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PureCommandSchedule.ScaledInterval(TimeSpan.FromSeconds(-1), 100));
        Assert.Throws<ArgumentOutOfRangeException>(() => PureCommandSchedule.ScaledInterval(TimeSpan.FromSeconds(1), 5));
        Assert.That(PureCommandSchedule.StartsBefore(TimeSpan.FromSeconds(59), TimeSpan.FromSeconds(60)), Is.True);
        Assert.That(PureCommandSchedule.StartsBefore(TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(60)), Is.False);
    }

    [Test]
    public void CuePlan_IndividualCommandsGiveOneUnitPerTechniqueAndWrap()
    {
        var plan = PureDrillCuePlan.Create(WorkoutPlanFixtures.Drill(), TechniqueCueStyle.Names, FighterStance.Orthodox);
        Assert.That(plan.Intro, Is.Empty);
        Assert.That(plan.Units.Select(u => u.Single().Name), Is.EqualTo(new[] { "jab", "cross" }));
        Assert.That(plan.UnitInterval, Is.EqualTo(TimeSpan.FromSeconds(2)));
        Assert.That(plan.UnitAt(2)!.Single().Name, Is.EqualTo("jab"));
        Assert.That(plan.UnitAt(3)!.Single().Name, Is.EqualTo("cross"));
    }

    [Test]
    public void CuePlan_CalledCombinationUsesOneUnitWithoutAnAddedPause()
    {
        var drill = new DrillPlan("called", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()], TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(450),
            performTime: TimeSpan.FromSeconds(4));

        var plan = PureDrillCuePlan.Create(drill, TechniqueCueStyle.Names, FighterStance.Orthodox);

        Assert.Multiple(() =>
        {
            Assert.That(plan.Units, Has.Count.EqualTo(1));
            Assert.That(plan.Units[0].Select(key => key.Name), Is.EqualTo(new[] { "jab", "cross" }));
            Assert.That(plan.UnitInterval, Is.EqualTo(TimeSpan.Zero));
        });
    }

    [Test]
    public void CuePlan_ContinuousAndCoachPacedUseOneWholeUnit()
    {
        var continuous = PureDrillCuePlan.Create(WorkoutPlanFixtures.Drill(mode: DrillExecutionMode.ContinuousSequence), TechniqueCueStyle.Names, FighterStance.Orthodox);
        Assert.That(continuous.Units, Has.Count.EqualTo(1));
        Assert.That(continuous.Units[0].Select(k => k.Name), Is.EqualTo(new[] { "jab", "cross" }));
        Assert.That(continuous.UnitInterval, Is.EqualTo(TimeSpan.FromSeconds(2)));

        var paced = PureDrillCuePlan.Create(WorkoutPlanFixtures.Drill(mode: DrillExecutionMode.CoachPacedRepetition), TechniqueCueStyle.Names, FighterStance.Orthodox);
        Assert.That(paced.Units, Has.Count.EqualTo(1));
        Assert.That(paced.UnitInterval, Is.EqualTo(TimeSpan.FromSeconds(6)));
    }

    [Test]
    public void CuePlan_SelfPacedAndConditioningAnnounceThenStaySilent()
    {
        var selfPaced = PureDrillCuePlan.Create(WorkoutPlanFixtures.Drill(mode: DrillExecutionMode.TimedSelfPacedRepetition, seconds: 30), TechniqueCueStyle.Names, FighterStance.Orthodox);
        Assert.That(selfPaced.Units, Is.Empty);
        Assert.That(selfPaced.UnitAt(0), Is.Null);
        Assert.That(selfPaced.Intro.Select(k => k.ToString()), Is.EqualTo(new[] { "technique.jab", "technique.cross", "duration.30-seconds" }));

        var noPhrase = PureDrillCuePlan.Create(WorkoutPlanFixtures.Drill(mode: DrillExecutionMode.Conditioning, seconds: 37), TechniqueCueStyle.Names, FighterStance.Orthodox);
        Assert.That(noPhrase.Intro.Select(k => k.Category), Is.All.EqualTo(AudioFragmentCategory.Technique));
        Assert.Throws<ArgumentNullException>(() => PureDrillCuePlan.Create(null!, TechniqueCueStyle.Names, FighterStance.Orthodox));
    }

    [TestCase(DrillExecutionMode.IndividualCommands)]
    [TestCase(DrillExecutionMode.ContinuousSequence)]
    [TestCase(DrillExecutionMode.CoachPacedRepetition)]
    [TestCase(DrillExecutionMode.TimedSelfPacedRepetition)]
    [TestCase(DrillExecutionMode.Conditioning)]
    [TestCase(DrillExecutionMode.CalledCombination)]
    public void CuePlan_LegacyRemovedTechniqueProducesNoCues(DrillExecutionMode mode)
    {
        var drill = new DrillPlan("legacy", WorkoutObjective.Technique, mode,
            [new TechniqueCall("switch-stance", TechniqueCategory.Footwork)],
            TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2),
            mode == DrillExecutionMode.CoachPacedRepetition ? TimeSpan.FromSeconds(6) : null,
            performTime: mode == DrillExecutionMode.CalledCombination ? TimeSpan.FromSeconds(3) : null);

        var plan = PureDrillCuePlan.Create(drill, TechniqueCueStyle.Names, FighterStance.Orthodox);

        Assert.Multiple(() =>
        {
            Assert.That(plan.Intro, Is.Empty);
            Assert.That(plan.Units, Is.Empty);
            Assert.That(plan.UnitInterval, Is.EqualTo(TimeSpan.Zero));
        });
    }

    private static DrillPlan DrillOf(DrillExecutionMode mode, params string[] techniqueIds) =>
        new("d", WorkoutObjective.Technique, mode,
            techniqueIds.Select(id => { var d = TechniqueCatalog.Default.Get(id); return new TechniqueCall(id, d.Category, d.Limb, d.TargetLevel); }).ToArray(),
            TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(2), mode == DrillExecutionMode.CoachPacedRepetition ? TimeSpan.FromSeconds(6) : null);

    [Test]
    public void CuePlan_NamesStyle_UsesBareClipForOppositeSideAndRestartsExplicit()
    {
        var plan = PureDrillCuePlan.Create(DrillOf(DrillExecutionMode.IndividualCommands, "jab", "cross", "lead-hook"), TechniqueCueStyle.Names, FighterStance.Orthodox);

        Assert.That(plan.Units.Select(u => u.Single().ToString()), Is.EqualTo(new[] { "technique.jab", "technique.cross", "technique.hook" }));
        Assert.That(plan.UnitAt(3)!.Single().ToString(), Is.EqualTo("technique.jab"));
    }

    [Test]
    public void CuePlan_RepeatedCombinationStartingWithSidedTechnique_RestartsExplicit()
    {
        // lead-hook (explicit, opens), cross, lead-hook (bare, opposite of cross); the next cycle opens explicit again.
        var plan = PureDrillCuePlan.Create(DrillOf(DrillExecutionMode.IndividualCommands, "lead-hook", "cross", "lead-hook"), TechniqueCueStyle.Names, FighterStance.Orthodox);

        Assert.That(plan.Units.Select(u => u.Single().ToString()), Is.EqualTo(new[] { "technique.left-hook", "technique.cross", "technique.hook" }));
        Assert.That(plan.UnitAt(3)!.Single().ToString(), Is.EqualTo("technique.left-hook"));
    }

    [Test]
    public void CuePlan_FirstSidedTechniqueOfAnyMode_IsExplicit()
    {
        foreach (var mode in new[] { DrillExecutionMode.IndividualCommands, DrillExecutionMode.ContinuousSequence, DrillExecutionMode.CoachPacedRepetition })
        {
            var plan = PureDrillCuePlan.Create(DrillOf(mode, "lead-hook", "cross"), TechniqueCueStyle.Names, FighterStance.Orthodox);

            Assert.That(plan.Units.SelectMany(u => u).First().ToString(), Is.EqualTo("technique.left-hook"), mode.ToString());
        }
    }

    [Test]
    public void CuePlan_NumbersStyle_VoicesStandardPunchNumbersAndAnnouncements()
    {
        var continuous = PureDrillCuePlan.Create(DrillOf(DrillExecutionMode.ContinuousSequence, "jab", "cross", "lead-hook", "rear-teep"), TechniqueCueStyle.Numbers, FighterStance.Orthodox);
        Assert.That(continuous.Units[0].Select(k => k.ToString()), Is.EqualTo(new[] { "technique.number-1", "technique.number-2", "technique.number-3", "technique.teep" }));

        var announced = PureDrillCuePlan.Create(DrillOf(DrillExecutionMode.TimedSelfPacedRepetition, "jab", "cross"), TechniqueCueStyle.Numbers, FighterStance.Orthodox);
        Assert.That(announced.Intro.Select(k => k.ToString()), Is.EqualTo(new[] { "technique.number-1", "technique.number-2", "duration.1-minute" }));
    }

    [Test]
    public void Timeline_ListsBlocksInOrderWithRestExceptAfterTheLast()
    {
        var plan = WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", restSeconds: 30), WorkoutPlanFixtures.Round("r2", restSeconds: 45)],
            warmUp: WorkoutPlanFixtures.Round("w", 120, 10),
            coolDown: WorkoutPlanFixtures.Round("c", 90, 20));
        var blocks = PureWorkoutTimeline.Blocks(plan);
        Assert.That(blocks.Select(b => (b.Index, b.Kind, b.Round.Id)), Is.EqualTo(new[]
        {
            (0, WorkoutBlockKind.WarmUp, "w"), (1, WorkoutBlockKind.Round, "r1"), (2, WorkoutBlockKind.Round, "r2"), (3, WorkoutBlockKind.CoolDown, "c"),
        }));
        Assert.That(blocks.Select(b => b.RestAfter.TotalSeconds), Is.EqualTo(new[] { 10d, 30d, 45d, 0d }));
        var total = blocks.Aggregate(TimeSpan.Zero, (sum, b) => sum + b.Round.Duration + b.RestAfter);
        Assert.That(total, Is.EqualTo(plan.TotalDuration));
    }

    [Test]
    public void Checkpoint_ValidatesAndComparesStructurally()
    {
        var saved = new DateTimeOffset(2026, 3, 1, 10, 0, 0, 123, TimeSpan.FromHours(2));
        WorkoutCheckpoint Make(int pace = 80) => new("w1", saved, 2, WorkoutExecutionState.Resting, true, TimeSpan.FromSeconds(12), 1, TimeSpan.FromSeconds(3), TimeSpan.FromMinutes(7), pace, [new PaceAdjustment(TimeSpan.FromMinutes(1), 80)]);
        var a = Make();
        Assert.That(a, Is.EqualTo(Make()));
        Assert.That(a.GetHashCode(), Is.EqualTo(Make().GetHashCode()));
        Assert.That(a, Is.Not.EqualTo(Make(100)));
        Assert.That(a.SavedAt.Offset, Is.EqualTo(TimeSpan.Zero));
        Assert.Throws<DomainValidationException>(() => _ = new WorkoutCheckpoint(" ", saved, 0, WorkoutExecutionState.Active, false, TimeSpan.Zero, 0, TimeSpan.Zero, TimeSpan.Zero, 100));
        Assert.Throws<DomainValidationException>(() => _ = new WorkoutCheckpoint("w", saved, -1, WorkoutExecutionState.Active, false, TimeSpan.Zero, 0, TimeSpan.Zero, TimeSpan.Zero, 100));
        Assert.Throws<DomainValidationException>(() => _ = new WorkoutCheckpoint("w", saved, 0, WorkoutExecutionState.Active, false, TimeSpan.FromSeconds(-1), 0, TimeSpan.Zero, TimeSpan.Zero, 100));
        Assert.Throws<DomainValidationException>(() => _ = new WorkoutCheckpoint("w", saved, 0, WorkoutExecutionState.Active, false, TimeSpan.Zero, 0, TimeSpan.Zero, TimeSpan.Zero, 5));
        Assert.Throws<DomainValidationException>(() => _ = new WorkoutCheckpoint("w", saved, 0, WorkoutExecutionState.Active, false, TimeSpan.Zero, -1, TimeSpan.Zero, TimeSpan.Zero, 100));
        Assert.Throws<DomainValidationException>(() => _ = new WorkoutCheckpoint("w", saved, 0, WorkoutExecutionState.Active, false, TimeSpan.Zero, 0, TimeSpan.FromSeconds(-1), TimeSpan.Zero, 100));
        Assert.Throws<DomainValidationException>(() => _ = new WorkoutCheckpoint("w", saved, 0, WorkoutExecutionState.Paused, false, TimeSpan.Zero, 0, TimeSpan.Zero, TimeSpan.Zero, 100));
        Assert.Throws<DomainValidationException>(() => _ = new WorkoutCheckpoint("w", saved, 0, WorkoutExecutionState.Completed, false, TimeSpan.Zero, 0, TimeSpan.Zero, TimeSpan.Zero, 100));
        var paused = Make();
        Assert.That(paused.IsPaused && paused.State == WorkoutExecutionState.Resting, Is.True);
        Assert.That(paused, Is.Not.EqualTo(new WorkoutCheckpoint("w1", saved, 2, WorkoutExecutionState.Resting, false, TimeSpan.FromSeconds(12), 1, TimeSpan.FromSeconds(3), TimeSpan.FromMinutes(7), 80, [new PaceAdjustment(TimeSpan.FromMinutes(1), 80)])));
    }

    // Warm-up 60 s + 10 s rest, two rounds of 100 s with 30 s between them, no rest after the last: 300 s.
    private static WorkoutPlan PositionPlan() => WorkoutPlanFixtures.Workout(
        [WorkoutPlanFixtures.Round("r1", 100, 30, WorkoutPlanFixtures.Drill("d1", DrillExecutionMode.Conditioning, 10)), WorkoutPlanFixtures.Round("r2", 100, 0, WorkoutPlanFixtures.Drill("d2", DrillExecutionMode.Conditioning, 10))],
        warmUp: WorkoutPlanFixtures.Round("w", 60, 10, WorkoutPlanFixtures.Drill("w-d", DrillExecutionMode.Conditioning, 10)));

    [TestCase(0, false, 0, 0)]
    [TestCase(0, false, 75, 60, Description = "a warm-up that overran counts as its planned length")]
    [TestCase(0, true, 4, 64)]
    [TestCase(1, false, 25, 95)]
    [TestCase(1, true, 90, 200)]
    [TestCase(2, false, 40, 240)]
    public void Timeline_PositionIsThePlannedTimePassed(int block, bool resting, int inSegment, int expected) =>
        Assert.That(PureWorkoutTimeline.Position(PureWorkoutTimeline.Blocks(PositionPlan()), block, resting, TimeSpan.FromSeconds(inSegment)), Is.EqualTo(TimeSpan.FromSeconds(expected)));

    [TestCase(0, true)]
    [TestCase(149, true)]
    [TestCase(150, false)]
    [TestCase(151, false)]
    public void Timeline_BeforeHalfMeansLessThanHalfOfThePlannedTime(int position, bool expected) =>
        Assert.That(PureWorkoutTimeline.IsBeforeHalf(PositionPlan(), TimeSpan.FromSeconds(position)), Is.EqualTo(expected));
}
