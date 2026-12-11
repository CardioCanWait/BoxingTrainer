using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

[TestFixture]
public sealed class WorkoutPlanTests
{
    [Test]
    public void TotalDuration_IncludesRestsButNoTrailingRest()
    {
        var plan = WorkoutPlanFixtures.Workout(); // 2 x 180s, rest 60s after each

        Assert.That(plan.TotalDuration, Is.EqualTo(TimeSpan.FromSeconds(180 + 60 + 180)));
    }

    [Test]
    public void TotalDuration_IncludesWarmUpAndCoolDown()
    {
        var warmUp = WorkoutPlanFixtures.Round("wu", 120, 30);
        var coolDown = WorkoutPlanFixtures.Round("cd", 90, 30);
        var plan = WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 180, 60)], warmUp, coolDown);

        // 120+30 + 180+60 + 90
        Assert.That(plan.TotalDuration, Is.EqualTo(TimeSpan.FromSeconds(480)));
    }

    [Test]
    public void Constructor_SnapshotsRounds()
    {
        var rounds = new List<RoundPlan> { WorkoutPlanFixtures.Round("r1") };
        var plan = WorkoutPlanFixtures.Workout(rounds.ToArray());
        rounds.Add(WorkoutPlanFixtures.Round("r2"));

        Assert.That(plan.Rounds, Has.Length.EqualTo(1));
    }

    [Test]
    public void Equality_IsStructuralIncludingMetadata()
    {
        var a = WorkoutPlanFixtures.Workout();
        var b = WorkoutPlanFixtures.Workout();
        var seeded = a with { };

        Assert.Multiple(() =>
        {
            Assert.That(a, Is.EqualTo(b));
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
            Assert.That(seeded, Is.EqualTo(a));
        });
    }

    [Test]
    public void Equality_DifferentRounds_IsNotEqual() =>
        Assert.That(WorkoutPlanFixtures.Workout(), Is.Not.EqualTo(WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1")])));

    [Test]
    public void Constructor_DuplicateRoundIdsAcrossWarmUpRoundsAndCoolDown_Throw()
    {
        Assert.Throws<DomainValidationException>(() => WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("x"), WorkoutPlanFixtures.Round("x")]));
        Assert.Throws<DomainValidationException>(() => WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("x")], warmUp: WorkoutPlanFixtures.Round("x")));
    }

    [Test]
    public void Constructor_DuplicateDrillIdsAcrossRounds_Throw() =>
        Assert.Throws<DomainValidationException>(() => WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 180, 0, WorkoutPlanFixtures.Drill("same")), WorkoutPlanFixtures.Round("r2", 180, 0, WorkoutPlanFixtures.Drill("same"))]));

    [TestCase(CombatSport.Boxing)]
    [TestCase(CombatSport.Kickboxing)]
    [TestCase(CombatSport.MuayThai)]
    public void Constructor_AcceptsAllSports(CombatSport sport) =>
        Assert.That(new WorkoutPlan("w", sport, "r", WorkoutObjective.SpeedAndPower, SkillLevel.Advanced, TrainingMode.HeavyBag, 9, [WorkoutPlanFixtures.Round()]).Sport, Is.EqualTo(sport));

    [Test]
    public void Constructor_AcceptsAllObjectives()
    {
        foreach (var objective in Enum.GetValues<WorkoutObjective>())
        {
            Assert.That(new WorkoutPlan("w", CombatSport.Boxing, "r", objective, SkillLevel.Beginner, TrainingMode.Shadowboxing, 1, [WorkoutPlanFixtures.Round()]).Objective, Is.EqualTo(objective));
        }
    }

    [Test]
    public void Constructor_InvalidInputs_Throw()
    {
        var rounds = new[] { WorkoutPlanFixtures.Round() };
        Assert.Multiple(() =>
        {
            Assert.Throws<DomainValidationException>(() => new WorkoutPlan("", CombatSport.Boxing, "r", WorkoutObjective.SpeedAndPower, SkillLevel.Beginner, TrainingMode.HeavyBag, 5, rounds));
            Assert.Throws<DomainValidationException>(() => new WorkoutPlan("w", CombatSport.Boxing, " ", WorkoutObjective.SpeedAndPower, SkillLevel.Beginner, TrainingMode.HeavyBag, 5, rounds));
            Assert.Throws<DomainValidationException>(() => new WorkoutPlan("w", (CombatSport)0, "r", WorkoutObjective.SpeedAndPower, SkillLevel.Beginner, TrainingMode.HeavyBag, 5, rounds));
            Assert.Throws<DomainValidationException>(() => new WorkoutPlan("w", CombatSport.Boxing, "r", WorkoutObjective.SpeedAndPower, SkillLevel.Beginner, TrainingMode.HeavyBag, 0, rounds));
            Assert.Throws<DomainValidationException>(() => new WorkoutPlan("w", CombatSport.Boxing, "r", WorkoutObjective.SpeedAndPower, SkillLevel.Beginner, TrainingMode.HeavyBag, 5, []));
            Assert.Throws<DomainValidationException>(() => new WorkoutPlan("w", CombatSport.Boxing, "r", WorkoutObjective.SpeedAndPower, SkillLevel.Beginner, TrainingMode.HeavyBag, 5, rounds, templateId: " "));
        });
    }
}
