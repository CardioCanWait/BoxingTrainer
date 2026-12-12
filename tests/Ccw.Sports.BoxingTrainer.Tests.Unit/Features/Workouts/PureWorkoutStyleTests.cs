using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>Verifies that unsupported legacy workout shapes are not resumed.</summary>
[TestFixture]
public sealed class PureWorkoutStyleTests
{
    [Test]
    public void NeedsUpgrade_RecognisesRepetitionAndLongBlocks()
    {
        static WorkoutPlan With(DrillPlan drill) => Workout([Round("r1", 120, 0, drill)]);
        static DrillPlan Timed(int seconds) => new("x", WorkoutObjective.Technique, DrillExecutionMode.Conditioning,
            [Jab()], TimeSpan.FromSeconds(seconds), TimeSpan.FromSeconds(1));
        static DrillPlan Finisher(int seconds) => new("f", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, [Jab(), Cross()],
            TimeSpan.FromSeconds(seconds), TimeSpan.FromMilliseconds(450), isFinisher: true, performTime: TimeSpan.FromSeconds(4));

        Assert.Multiple(() =>
        {
            foreach (var mode in new[] { DrillExecutionMode.IndividualCommands, DrillExecutionMode.ContinuousSequence,
                         DrillExecutionMode.CoachPacedRepetition, DrillExecutionMode.TimedSelfPacedRepetition })
            {
                Assert.That(PureWorkoutStyle.NeedsUpgrade(With(Drill("d", mode))), Is.True, mode.ToString());
            }

            Assert.That(PureWorkoutStyle.NeedsUpgrade(With(Timed(31))), Is.True);
            Assert.That(PureWorkoutStyle.NeedsUpgrade(With(Timed(30))), Is.False);
            Assert.That(PureWorkoutStyle.NeedsUpgrade(With(Finisher(31))), Is.True);
            Assert.That(PureWorkoutStyle.NeedsUpgrade(With(Finisher(30))), Is.False);
        });
    }

    [Test]
    public void NeedsUpgrade_InspectsWarmUpAndCoolDownDrills()
    {
        var repeated = Drill("warm-repeat", DrillExecutionMode.IndividualCommands);
        var warmUp = Round("warm-up", 120, 0, repeated);
        var round = Round("main", 120, 0, CalledDrill("main-call"));
        var coolDown = Round("cool-down", 120, 0,
            new DrillPlan("timed", WorkoutObjective.Technique, DrillExecutionMode.Conditioning, [Jab()], TimeSpan.FromSeconds(31), TimeSpan.FromSeconds(1)));

        Assert.Multiple(() =>
        {
            Assert.That(PureWorkoutStyle.NeedsUpgrade(Workout([round], warmUp)), Is.True, "warm-up drills are included");
            Assert.That(PureWorkoutStyle.NeedsUpgrade(Workout([round], coolDown: coolDown)), Is.True, "cool-down drills are included");
            Assert.That(PureWorkoutStyle.NeedsUpgrade(Workout([round])), Is.False, "optional blocks may be absent");
        });
    }
}
