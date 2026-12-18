using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>Tests of the workout outline that feeds the summary page: order, round numbering, rests, drill modes and agreement with the plan's duration.</summary>
[TestFixture]
public sealed class PureWorkoutOutlineTests
{
    [Test]
    public void Create_RejectsNullPlan() => Assert.Throws<ArgumentNullException>(() => PureWorkoutOutline.Create(null!));

    [Test]
    public void Create_ListsBlocksInRunningOrderWithRoundNumbers()
    {
        var plan = Workout([Round("r1"), Round("r2"), Round("r3")], warmUp: Round("w"), coolDown: Round("c"));

        var outline = PureWorkoutOutline.Create(plan);

        Assert.That(outline.Blocks.Select(b => b.Kind), Is.EqualTo(new[]
        {
            WorkoutBlockKind.WarmUp, WorkoutBlockKind.Round, WorkoutBlockKind.Round, WorkoutBlockKind.Round, WorkoutBlockKind.CoolDown,
        }));
        Assert.That(outline.Blocks.Select(b => b.RoundNumber), Is.EqualTo(new int?[] { null, 1, 2, 3, null }));
        Assert.That(outline.RoundCount, Is.EqualTo(3));
    }

    [Test]
    public void Create_WithoutWarmUpOrCoolDownHasOnlyRounds()
    {
        var outline = PureWorkoutOutline.Create(Workout([Round("r1"), Round("r2")]));

        Assert.That(outline.Blocks, Has.Count.EqualTo(2));
        Assert.That(outline.Blocks.All(b => b.Kind == WorkoutBlockKind.Round), Is.True);
    }

    [Test]
    public void Create_HasNoRestAfterTheLastBlock()
    {
        var outline = PureWorkoutOutline.Create(Workout([Round("r1", restSeconds: 60), Round("r2", restSeconds: 45)]));

        Assert.That(outline.Blocks.Select(b => b.RestAfter), Is.EqualTo(new[] { TimeSpan.FromSeconds(60), TimeSpan.Zero }));
    }

    [Test]
    public void Create_TotalDurationMatchesThePlan()
    {
        var plan = Workout([Round("r1"), Round("r2")], warmUp: Round("w", 120, 30), coolDown: Round("c", 90, 0));

        Assert.That(PureWorkoutOutline.Create(plan).TotalDuration, Is.EqualTo(plan.TotalDuration));
    }

    [Test]
    public void Create_CarriesGoalModeAndIntensity()
    {
        var outline = PureWorkoutOutline.Create(Workout());

        Assert.That(outline.Goal, Is.EqualTo(WorkoutObjective.Technique));
        Assert.That(outline.TrainingMode, Is.EqualTo(TrainingMode.Shadowboxing));
        Assert.That(outline.Intensity, Is.EqualTo(4));
    }

    [Test]
    public void Create_KeepsEachBlocksOwnFocus()
    {
        var power = new RoundPlan("r1", WorkoutObjective.SpeedAndPower, TimeSpan.FromSeconds(180), [Drill("d1")], 5, TimeSpan.FromSeconds(60));
        var outline = PureWorkoutOutline.Create(Workout([power, Round("r2")]));

        Assert.That(outline.Blocks.Select(b => b.Focus), Is.EqualTo(new[] { WorkoutObjective.SpeedAndPower, WorkoutObjective.Technique }));
    }

    [TestCase(DrillExecutionMode.IndividualCommands)]
    [TestCase(DrillExecutionMode.ContinuousSequence)]
    [TestCase(DrillExecutionMode.CoachPacedRepetition)]
    [TestCase(DrillExecutionMode.TimedSelfPacedRepetition)]
    [TestCase(DrillExecutionMode.Conditioning)]
    public void Create_CarriesEveryDrillModeWithTechniquesAndCadence(DrillExecutionMode mode)
    {
        var outline = PureWorkoutOutline.Create(Workout([Round("r1", 180, 60, Drill("d1", mode, 60))]));

        var drill = outline.Blocks.Single().Drills.Single();
        Assert.That(drill.Mode, Is.EqualTo(mode));
        Assert.That(drill.Techniques.Select(t => t.TechniqueId), Is.EqualTo(new[] { "jab", "cross" }));
        Assert.That(drill.Duration, Is.EqualTo(TimeSpan.FromSeconds(60)));
        Assert.That(drill.CommandInterval, Is.EqualTo(TimeSpan.FromSeconds(2)));
        Assert.That(drill.RepeatInterval, Is.EqualTo(mode == DrillExecutionMode.CoachPacedRepetition ? TimeSpan.FromSeconds(6) : (TimeSpan?)null));
    }

    [Test]
    public void Create_CarriesFinisherFlagAndIntervalSchedule()
    {
        var finisher = new DrillPlan("f1", WorkoutObjective.SpeedAndPower, DrillExecutionMode.Conditioning, [Jab()], TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(1), isFinisher: true);
        var intervals = new IntervalSchedule(TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(10), 4);
        var round = new RoundPlan("r1", WorkoutObjective.HighIntensityIntervalTraining, TimeSpan.FromSeconds(180), [finisher], 7, TimeSpan.FromSeconds(60), intervals);

        var block = PureWorkoutOutline.Create(Workout([round])).Blocks.Single();

        Assert.That(block.Drills.Single().IsFinisher, Is.True);
        Assert.That(block.Intervals, Is.EqualTo(intervals));
    }

    [Test]
    public void Create_CompressesAdjacentIdenticalCalledCombinationsWithoutReordering()
    {
        var first = CalledDrill("first");
        var repeated = CalledDrill("repeated", TimeSpan.FromMilliseconds(900));
        var different = new DrillPlan("different", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [Jab(), Cross(), new TechniqueCall("lead-hook", TechniqueCategory.Punch, StanceLimb.LeadHand)],
            TimeSpan.FromSeconds(8), TimeSpan.FromMilliseconds(450), performTime: TimeSpan.FromSeconds(3));
        var firstAgain = CalledDrill("first-again");
        var round = Round("r1", 180, 0, first, repeated, different, firstAgain);

        var drills = PureWorkoutOutline.Create(Workout([round])).Blocks.Single().Drills;

        Assert.That(drills.Select(drill => drill.Techniques.Select(technique => technique.TechniqueId).ToArray()), Is.EqualTo(new[]
        {
            new[] { "jab", "cross" }, new[] { "jab", "cross", "lead-hook" }, new[] { "jab", "cross" },
        }));
        Assert.That(drills.Select(drill => drill.RepetitionCount).ToArray(), Is.EqualTo(new[] { 2, 1, 1 }));
        Assert.That(drills.Select(drill => drill.Duration).ToArray(), Is.EqualTo(new[]
        {
            TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(10),
        }));
    }

    [Test]
    public void Create_CompressesAnExactRepeatedCombinationProgressionByPosition()
    {
        var jab = CalledDrill("jab", [Jab()]);
        var doubleJab = CalledDrill("double-jab", [Jab(), Jab()]);
        var jabCross = CalledDrill("jab-cross", [Jab(), Jab(), Cross()]);
        var round = Round("r1", 180, 0,
            jab,
            doubleJab,
            jabCross,
            CalledDrill("jab-again", [Jab()]),
            CalledDrill("double-jab-again", [Jab(), Jab()]),
            CalledDrill("jab-cross-again", [Jab(), Jab(), Cross()]));

        var drills = PureWorkoutOutline.Create(Workout([round])).Blocks.Single().Drills;

        Assert.That(drills.Select(drill => drill.Techniques.Select(technique => technique.TechniqueId).ToArray()), Is.EqualTo(new[]
        {
            new[] { "jab" }, new[] { "jab", "jab" }, new[] { "jab", "jab", "cross" },
        }));
        Assert.That(drills.Select(drill => drill.RepetitionCount).ToArray(), Is.EqualTo(new[] { 2, 2, 2 }));
        Assert.That(drills.Select(drill => drill.Duration).ToArray(), Is.EqualTo(new[]
        {
            TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(20),
        }));
    }

    [TestCase(new[] { "jab", "cross", "jab", "jab", "cross", "cross" }, new[] { 1, 1, 2, 2 })]
    [TestCase(new[] { "jab", "jab", "cross", "jab", "cross" }, new[] { 2, 1, 1, 1 })]
    public void CompressRepeatedCalls_DoesNotMergeCyclesWithUnequalAdjacentCounts(string[] sequence, int[] expectedCounts)
    {
        var planDrills = sequence.Select((technique, index) => CalledDrill($"call-{index}", [TechniqueFor(technique)])).ToArray();
        var compressed = PureWorkoutOutline.Create(Workout([Round("r1", 180, 0, planDrills)])).Blocks.Single().Drills;

        Assert.That(compressed.Select(drill => drill.RepetitionCount), Is.EqualTo(expectedCounts));
        Assert.That(compressed.SelectMany(drill => Enumerable.Repeat(drill.Techniques.Single().TechniqueId, drill.RepetitionCount)), Is.EqualTo(sequence));
    }

    [TestCase(12, 450)]
    [TestCase(10, 600)]
    public void CompressRepeatedCalls_DoesNotMergeCyclesWithDifferentTimingOrCadence(int thirdDurationSeconds, int thirdCommandIntervalMilliseconds)
    {
        var round = Round("r1", 180, 0,
            CalledDrill("jab-1", [Jab()]),
            CalledDrill("cross-1", [Cross()]),
            CalledDrill("jab-2", [Jab()], TimeSpan.FromSeconds(thirdDurationSeconds), TimeSpan.FromMilliseconds(thirdCommandIntervalMilliseconds)),
            CalledDrill("cross-2", [Cross()]));

        var drills = PureWorkoutOutline.Create(Workout([round])).Blocks.Single().Drills;

        Assert.That(drills.Select(drill => drill.RepetitionCount), Is.EqualTo(new[] { 1, 1, 1, 1 }));
        Assert.That(drills.Select(drill => drill.Techniques.Single().TechniqueId), Is.EqualTo(new[] { "jab", "cross", "jab", "cross" }));
    }

    [Test]
    public void Create_CompressesAProgressionRepeatedThreeTimes()
    {
        var jab = CalledDrill("jab", [Jab()]);
        var doubleJab = CalledDrill("double-jab", [Jab(), Jab()]);
        var jabCross = CalledDrill("jab-cross", [Jab(), Jab(), Cross()]);
        var round = Round("r1", 180, 0,
            jab, doubleJab, jabCross,
            CalledDrill("jab-again", [Jab()]),
            CalledDrill("double-jab-again", [Jab(), Jab()]),
            CalledDrill("jab-cross-again", [Jab(), Jab(), Cross()]),
            CalledDrill("jab-third", [Jab()]),
            CalledDrill("double-jab-third", [Jab(), Jab()]),
            CalledDrill("jab-cross-third", [Jab(), Jab(), Cross()]));

        var drills = PureWorkoutOutline.Create(Workout([round])).Blocks.Single().Drills;

        Assert.That(drills.Select(drill => drill.RepetitionCount), Is.EqualTo(new[] { 3, 3, 3 }));
    }

    [Test]
    public void Create_LeavesPartialTrailingProgressionInAuthoredOrder()
    {
        var round = Round("r1", 180, 0,
            CalledDrill("jab", [Jab()]),
            CalledDrill("double-jab", [Jab(), Jab()]),
            CalledDrill("jab-cross", [Jab(), Jab(), Cross()]),
            CalledDrill("jab-again", [Jab()]),
            CalledDrill("double-jab-again", [Jab(), Jab()]));

        var drills = PureWorkoutOutline.Create(Workout([round])).Blocks.Single().Drills;

        Assert.That(drills.Select(drill => drill.RepetitionCount), Is.EqualTo(new[] { 1, 1, 1, 1, 1 }));
        Assert.That(drills.Select(drill => drill.Techniques.Select(technique => technique.TechniqueId).ToArray()), Is.EqualTo(new[]
        {
            new[] { "jab" }, new[] { "jab", "jab" }, new[] { "jab", "jab", "cross" }, new[] { "jab" }, new[] { "jab", "jab" },
        }));
    }

    [Test]
    public void Create_DoesNotCompressProgressionAcrossNonCalledDrillsOrFinishers()
    {
        var firstJab = CalledDrill("jab", [Jab()]);
        var firstCross = CalledDrill("cross", [Cross()]);
        var individual = Drill("individual", DrillExecutionMode.IndividualCommands);
        var finisher = new DrillPlan("finisher", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [Jab()], TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(450), isFinisher: true,
            performTime: TimeSpan.FromSeconds(4));
        var round = Round("r1", 180, 0,
            firstJab,
            firstCross,
            individual,
            CalledDrill("jab-again", [Jab()]),
            CalledDrill("cross-again", [Cross()]),
            finisher,
            CalledDrill("jab-after-finisher", [Jab()]),
            CalledDrill("cross-after-finisher", [Cross()]));

        var drills = PureWorkoutOutline.Create(Workout([round])).Blocks.Single().Drills;

        Assert.That(drills.Select(drill => drill.RepetitionCount), Is.EqualTo(new[] { 1, 1, 1, 1, 1, 1, 1, 1 }));
    }

    [Test]
    public void Create_DoesNotCompressFinishersOrCallsAcrossRounds()
    {
        var first = CalledDrill("first");
        var repeated = CalledDrill("repeated");
        var finisher = new DrillPlan("finisher", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [Jab(), Cross()], TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(450), isFinisher: true,
            performTime: TimeSpan.FromSeconds(4));

        var outline = PureWorkoutOutline.Create(Workout([
            Round("r1", 180, 60, first),
            Round("r2", 180, 0, repeated, finisher),
        ]));

        var rounds = outline.Blocks.Where(block => block.Kind == WorkoutBlockKind.Round).ToArray();
        Assert.That(rounds[0].Drills.Select(drill => drill.RepetitionCount).ToArray(), Is.EqualTo(new[] { 1 }));
        Assert.That(rounds[1].Drills.Select(drill => drill.RepetitionCount).ToArray(), Is.EqualTo(new[] { 1, 1 }));
    }

    private static TechniqueCall TechniqueFor(string techniqueId) => techniqueId switch
    {
        "jab" => Jab(),
        "cross" => Cross(),
        _ => throw new ArgumentOutOfRangeException(nameof(techniqueId), techniqueId, "Unknown test technique."),
    };

    private static DrillPlan CalledDrill(string id, TimeSpan? commandInterval = null) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, [Jab(), Cross()],
            TimeSpan.FromSeconds(10), commandInterval ?? TimeSpan.FromMilliseconds(450), performTime: TimeSpan.FromSeconds(4));

    private static DrillPlan CalledDrill(string id, IReadOnlyList<TechniqueCall> techniques, TimeSpan? duration = null, TimeSpan? commandInterval = null) =>
        new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, techniques,
            duration ?? TimeSpan.FromSeconds(10), commandInterval ?? TimeSpan.FromMilliseconds(450), performTime: TimeSpan.FromSeconds(4));
}
