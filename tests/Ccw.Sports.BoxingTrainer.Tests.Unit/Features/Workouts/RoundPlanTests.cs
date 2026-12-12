using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

[TestFixture]
public sealed class RoundPlanTests
{
    [Test]
    public void Equality_IsStructural() =>
        Assert.That(WorkoutPlanFixtures.Round(), Is.EqualTo(WorkoutPlanFixtures.Round()));

    [Test]
    public void Constructor_DrillsExceedingRound_Throw() =>
        Assert.Throws<DomainValidationException>(() => WorkoutPlanFixtures.Round("r", 90, 0, WorkoutPlanFixtures.Drill("a", seconds: 60), WorkoutPlanFixtures.Drill("b", seconds: 40)));

    [Test]
    public void Constructor_DrillsExactlyFillingRound_AreAccepted() =>
        Assert.DoesNotThrow(() => WorkoutPlanFixtures.Round("r", 100, 0, WorkoutPlanFixtures.Drill("a", seconds: 60), WorkoutPlanFixtures.Drill("b", seconds: 40)));

    [Test]
    public void Constructor_DuplicateDrillIds_Throw() =>
        Assert.Throws<DomainValidationException>(() => WorkoutPlanFixtures.Round("r", 300, 0, WorkoutPlanFixtures.Drill("a"), WorkoutPlanFixtures.Drill("a")));

    [Test]
    public void Constructor_IntervalsLongerThanRound_Throw() =>
        Assert.Throws<DomainValidationException>(() => new RoundPlan("r", WorkoutObjective.HighIntensityIntervalTraining, TimeSpan.FromSeconds(60), [WorkoutPlanFixtures.Drill()], 5, TimeSpan.Zero,
            new IntervalSchedule(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30), 2)));

    [Test]
    public void Constructor_WithIntervals_KeepsThem()
    {
        var schedule = new IntervalSchedule(TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(10), 4);
        var round = new RoundPlan("r", WorkoutObjective.HighIntensityIntervalTraining, TimeSpan.FromSeconds(120), [WorkoutPlanFixtures.Drill()], 5, TimeSpan.Zero, schedule);

        Assert.That(round.Intervals, Is.EqualTo(schedule));
    }

    [TestCase(0)]
    [TestCase(11)]
    public void Constructor_DifficultyOutOfRange_Throws(int difficulty) =>
        Assert.Throws<DomainValidationException>(() => new RoundPlan("r", WorkoutObjective.Technique, TimeSpan.FromSeconds(60), [WorkoutPlanFixtures.Drill()], difficulty, TimeSpan.Zero));

    [Test]
    public void Constructor_NoDrillsOrNegativeRest_Throw()
    {
        Assert.Throws<DomainValidationException>(() => new RoundPlan("r", WorkoutObjective.Technique, TimeSpan.FromSeconds(60), [], 3, TimeSpan.Zero));
        Assert.Throws<DomainValidationException>(() => new RoundPlan("r", WorkoutObjective.Technique, TimeSpan.FromSeconds(60), [WorkoutPlanFixtures.Drill()], 3, TimeSpan.FromSeconds(-1)));
    }
}
