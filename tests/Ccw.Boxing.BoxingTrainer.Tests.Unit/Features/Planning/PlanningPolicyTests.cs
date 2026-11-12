using Ccw.Boxing.BoxingTrainer.Domain.Planning;
using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Planning;

[TestFixture]
public sealed class PlanningPolicyTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;

    private static TransitionMatrix Matrix(SportRuleset ruleset, SkillLevel skill) => TransitionMatrix.Create(Catalog, ruleset, skill);

    [Test]
    public void Rest_IsWithinBoundsAndRoundedToFiveSeconds_ForEveryCombination()
    {
        foreach (var objective in Enum.GetValues<WorkoutObjective>())
        {
            foreach (var skill in Enum.GetValues<SkillLevel>())
            {
                for (var intensity = 1; intensity <= 10; intensity++)
                {
                    var rest = RestSchedulePolicy.RestAfterRound(objective, intensity, skill);
                    Assert.That(rest, Is.InRange(TimeSpan.FromSeconds(20), TimeSpan.FromMinutes(3)));
                    Assert.That(rest.TotalSeconds % 5, Is.Zero);
                }
            }
        }
    }

    [Test]
    public void Rest_GrowsWithIntensityAndShrinksWithSkill_AndAerobicRestsLessThanPower()
    {
        var low = RestSchedulePolicy.RestAfterRound(WorkoutObjective.Power, 1, SkillLevel.Intermediate);
        var high = RestSchedulePolicy.RestAfterRound(WorkoutObjective.Power, 10, SkillLevel.Intermediate);
        Assert.That(high, Is.GreaterThan(low));

        Assert.That(RestSchedulePolicy.RestAfterRound(WorkoutObjective.Power, 5, SkillLevel.Beginner),
            Is.GreaterThan(RestSchedulePolicy.RestAfterRound(WorkoutObjective.Power, 5, SkillLevel.Advanced)));
        Assert.That(RestSchedulePolicy.RestAfterRound(WorkoutObjective.AerobicConditioning, 5, SkillLevel.Intermediate),
            Is.LessThan(RestSchedulePolicy.RestAfterRound(WorkoutObjective.Power, 5, SkillLevel.Intermediate)));
    }

    [Test]
    public void Rest_RejectsOutOfRangeIntensity() =>
        Assert.Throws<DomainValidationException>(() => RestSchedulePolicy.RestAfterRound(WorkoutObjective.Technique, 11, SkillLevel.Beginner));

    [TestCase("Boxing", SkillLevel.Beginner)]
    [TestCase("Boxing", SkillLevel.Advanced)]
    [TestCase("MuayThai", SkillLevel.Intermediate)]
    public void WarmUpAndCoolDown_AreValidRoundsWithRampingAndFadingIntensity(string rulesetName, SkillLevel skill)
    {
        var ruleset = SportRuleset.All.Single(r => r.ToString().StartsWith(rulesetName, StringComparison.Ordinal));
        var planner = new WarmUpCoolDownPlanner(Matrix(ruleset, skill), seed: 7);

        var warmUp = planner.WarmUp("warm", 8, RestSchedulePolicy.TransitionRest);
        var coolDown = planner.CoolDown("cool", 8);

        Assert.That(warmUp.Duration, Is.EqualTo(WarmUpCoolDownPlanner.WarmUpDuration(skill, 8)).Within(TimeSpan.FromSeconds(10)));
        Assert.That(warmUp.RelativeDifficulty, Is.LessThanOrEqualTo(4));
        Assert.That(warmUp.RestAfter, Is.EqualTo(RestSchedulePolicy.TransitionRest));
        Assert.That(warmUp.Drills.Select(d => d.ExecutionMode), Is.All.EqualTo(DrillExecutionMode.TimedSelfPacedRepetition));
        Assert.That(coolDown.RelativeDifficulty, Is.LessThanOrEqualTo(2));
        Assert.That(coolDown.RestAfter, Is.EqualTo(TimeSpan.Zero));
        foreach (var drill in warmUp.Drills.Concat(coolDown.Drills))
        {
            Assert.That(new SequenceValidator(Matrix(ruleset, skill)).Validate(drill.Techniques.Select(t => t.TechniqueId), Catalog).IsValid, Is.True);
            Assert.That(drill.Techniques.Select(t => t.Category), Does.Not.Contain(TechniqueCategory.Conditioning));
        }
    }

    [Test]
    public void WarmUpAndCoolDown_AreDeterministicPerSeed()
    {
        var matrix = Matrix(SportRuleset.Boxing, SkillLevel.Intermediate);
        var a = new WarmUpCoolDownPlanner(matrix, 3).WarmUp("w", 5, TimeSpan.FromSeconds(20));
        var b = new WarmUpCoolDownPlanner(matrix, 3).WarmUp("w", 5, TimeSpan.FromSeconds(20));
        Assert.That(a, Is.EqualTo(b));
    }

    [Test]
    public void WarmUpAndCoolDown_NeverExceedWorkoutIntensityOrCaps()
    {
        var planner = new WarmUpCoolDownPlanner(Matrix(SportRuleset.Boxing, SkillLevel.Beginner), 1);
        Assert.That(planner.WarmUp("w", 1, TimeSpan.Zero).RelativeDifficulty, Is.EqualTo(1));
        Assert.That(planner.CoolDown("c", 1).RelativeDifficulty, Is.EqualTo(1));

        var tight = new WorkoutDurationCaps(TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(10), 5, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(30));
        Assert.That(WarmUpCoolDownPlanner.WarmUpDuration(SkillLevel.Beginner, 10, tight), Is.EqualTo(TimeSpan.FromMinutes(1)));
        Assert.That(WarmUpCoolDownPlanner.CoolDownDuration(10, tight), Is.EqualTo(TimeSpan.FromMinutes(1)));
    }

    [Test]
    public void Request_ValidatesRoundsDurationAndObjectives()
    {
        WorkoutPlanRequest Make(int rounds, TimeSpan duration, ProgressionStrategy strategy = ProgressionStrategy.IndependentFocusRounds, IEnumerable<WorkoutObjective>? objectives = null) =>
            new(CombatSport.Boxing, SkillLevel.Beginner, WorkoutObjective.Technique, strategy, rounds, duration, 5, 1, roundObjectives: objectives);

        Assert.DoesNotThrow(() => Make(3, TimeSpan.FromMinutes(3)));
        Assert.Throws<DomainValidationException>(() => Make(0, TimeSpan.FromMinutes(3)));
        Assert.Throws<DomainValidationException>(() => Make(21, TimeSpan.FromMinutes(3)));
        Assert.Throws<DomainValidationException>(() => Make(3, TimeSpan.FromSeconds(10)));
        Assert.Throws<DomainValidationException>(() => Make(3, TimeSpan.FromMinutes(11)));
        Assert.Throws<DomainValidationException>(() => Make(2, TimeSpan.FromMinutes(3), objectives: [WorkoutObjective.Power]));
        Assert.Throws<DomainValidationException>(() => Make(2, TimeSpan.FromMinutes(3), ProgressionStrategy.TechnicalProgression, [WorkoutObjective.Power, WorkoutObjective.Technique]));
        Assert.That(Make(2, TimeSpan.FromMinutes(3), objectives: [WorkoutObjective.Power, WorkoutObjective.Technique]).RoundObjectives, Has.Length.EqualTo(2));
    }

    [Test]
    public void Caps_RejectInconsistentValues() =>
        Assert.Throws<DomainValidationException>(() => new WorkoutDurationCaps(TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(1), 5, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(30)));

    [Test]
    public void SmallestAcceptedCaps_StillProduceGeneratableWarmUpAndCoolDown()
    {
        var smallest = new WorkoutDurationCaps(TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(10), 5, WorkoutDurationCaps.MinWarmUpOrCoolDown, WorkoutDurationCaps.MinWarmUpOrCoolDown, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(30));
        foreach (var ruleset in SportRuleset.All)
        {
            foreach (var skill in Enum.GetValues<SkillLevel>())
            {
                for (var intensity = 1; intensity <= 10; intensity++)
                {
                    var planner = new WarmUpCoolDownPlanner(Matrix(ruleset, skill), intensity, smallest);
                    Assert.That(planner.WarmUp("w", intensity, TimeSpan.Zero).Duration, Is.LessThanOrEqualTo(smallest.MaxWarmUp), $"{ruleset}@{skill}/{intensity}");
                    Assert.That(planner.CoolDown("c", intensity).Duration, Is.LessThanOrEqualTo(smallest.MaxCoolDown), $"{ruleset}@{skill}/{intensity}");
                }
            }
        }
    }

    [Test]
    public void Caps_RejectAWorkoutShorterThanOneRound() =>
        Assert.Throws<DomainValidationException>(() => new WorkoutDurationCaps(TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(10), 5, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(4)));

    [Test]
    public void Caps_RejectWarmUpAndCoolDownBelowTheMinimum()
    {
        Assert.Throws<DomainValidationException>(() => new WorkoutDurationCaps(TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(10), 5, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(30)));
        Assert.Throws<DomainValidationException>(() => new WorkoutDurationCaps(TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(10), 5, TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(59), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(30)));
    }
}
