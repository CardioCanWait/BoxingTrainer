using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Planning;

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

        var warmUp = planner.WarmUp("warm", 8, RestSchedulePolicy.TransitionRest)!;
        var coolDown = planner.CoolDown("cool", 8)!;

        Assert.That(warmUp.Duration, Is.EqualTo(WarmUpCoolDownPlanner.WarmUpDuration(skill, 8)).Within(TimeSpan.FromSeconds(10)));
        Assert.That(warmUp.RelativeDifficulty, Is.LessThanOrEqualTo(4));
        Assert.That(warmUp.RestAfter, Is.EqualTo(RestSchedulePolicy.TransitionRest));
        Assert.That(coolDown.RelativeDifficulty, Is.LessThanOrEqualTo(2));
        Assert.That(coolDown.RestAfter, Is.EqualTo(TimeSpan.Zero));
        foreach (var drill in warmUp.Drills.Concat(coolDown.Drills))
        {
            Assert.That(new SequenceValidator(Matrix(ruleset, skill)).Validate(drill.Techniques.Select(t => t.TechniqueId), Catalog).IsValid, Is.True);
            Assert.That(drill.Techniques.Select(t => t.Category), Does.Not.Contain(TechniqueCategory.Conditioning));
        }
    }

    private static readonly string[] Exercises = ["light-bounce", "arm-circles", "jumping-jacks", "hip-circles", "high-knees"];

    [Test]
    public void WarmUp_IsFiveExercisesThenCalledBlock()
    {
        var warmUp = new WarmUpCoolDownPlanner(Matrix(SportRuleset.MuayThai, SkillLevel.Advanced), 3).WarmUp("w", 8, TimeSpan.FromSeconds(20))!;

        Assert.Multiple(() =>
        {
            Assert.That(warmUp.Duration, Is.EqualTo(TimeSpan.FromSeconds(195)));
            Assert.That(warmUp.Drills.Take(5).Select(d => d.Techniques.Single().TechniqueId), Is.EqualTo(Exercises));
            Assert.That(warmUp.Drills.Take(5).Select(d => (d.ExecutionMode, d.Duration)), Has.All.EqualTo((DrillExecutionMode.Conditioning, TimeSpan.FromSeconds(30))));
            Assert.That(warmUp.Drills.Skip(5), Is.Not.Empty);
            Assert.That(warmUp.Drills.Skip(5).Select(d => d.ExecutionMode), Has.All.EqualTo(DrillExecutionMode.CalledCombination));
            Assert.That(warmUp.Drills.Skip(5).SelectMany(d => d.Techniques).Select(t => t.Category), Has.All.EqualTo(TechniqueCategory.Punch));
            Assert.That(warmUp.Drills.Skip(5).Select(d => d.CommandInterval), Has.All.EqualTo(TimeSpan.FromMilliseconds(450)), "easy, beginner pace");
        });
    }

    [Test]
    public void CoolDown_IsEasyCalledPunches()
    {
        var coolDown = new WarmUpCoolDownPlanner(Matrix(SportRuleset.KickboxingK1, SkillLevel.Advanced), 3).CoolDown("c", 8)!;

        Assert.Multiple(() =>
        {
            Assert.That(coolDown.Duration, Is.EqualTo(TimeSpan.FromMinutes(3)));
            Assert.That(coolDown.Drills.Select(d => d.ExecutionMode), Has.All.EqualTo(DrillExecutionMode.CalledCombination));
            Assert.That(coolDown.Drills.Select(d => d.IsFinisher), Has.All.False);
            Assert.That(coolDown.Drills.SelectMany(d => d.Techniques).Select(t => t.Category), Has.All.EqualTo(TechniqueCategory.Punch));
            Assert.That(coolDown.Drills.Max(d => d.Techniques.Length), Is.LessThanOrEqualTo(3));
            Assert.That(coolDown.Drills.Sum(d => d.Duration.TotalSeconds), Is.GreaterThan(165));
        });
    }

    [Test]
    public void WarmUpAndCoolDown_HonourExclusionsEvenWhenNoPunchIsLeft()
    {
        var noPunches = Catalog.InCategory(TechniqueCategory.Punch).Aggregate(EmphasisProfile.Default.With("jumping-jacks", TechniqueEmphasis.Excluded),
            (p, t) => p.With(t.Id, TechniqueEmphasis.Excluded));
        var kicking = new WarmUpCoolDownPlanner(Matrix(SportRuleset.KickboxingK1, SkillLevel.Beginner), 1, emphasis: noPunches);
        var boxing = new WarmUpCoolDownPlanner(Matrix(SportRuleset.Boxing, SkillLevel.Beginner), 1, emphasis: noPunches);

        var warmUp = kicking.WarmUp("w", 5, TimeSpan.Zero)!;
        var ids = warmUp.Drills.SelectMany(d => d.Techniques).Select(t => t.TechniqueId).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(ids, Does.Not.Contain("jumping-jacks").And.Not.Contain("jab").And.Not.Contain("cross"));
            Assert.That(boxing.WarmUp("w", 5, TimeSpan.Zero)!.Drills.Select(d => d.ExecutionMode), Has.All.EqualTo(DrillExecutionMode.Conditioning));
            Assert.That(boxing.CoolDown("c", 5), Is.Null, "nothing can be called, so there is no cool-down");
            var movementsOnly = boxing.WarmUp("w", 5, TimeSpan.Zero)!;
            Assert.That(movementsOnly.Duration, Is.EqualTo(TimeSpan.FromSeconds(33 * movementsOnly.Drills.Length)), "no silent time is kept for calls that cannot be made");
        });
    }

    [TestCase(0, 195)]
    [TestCase(2, 129)]
    [TestCase(5, 30)]
    public void WarmUp_ShrinksWithTheMovementsTheAthleteExcluded(int excluded, int seconds)
    {
        var emphasis = Exercises.Take(excluded).Aggregate(EmphasisProfile.Default, (p, id) => p.With(id, TechniqueEmphasis.Excluded));
        var warmUp = new WarmUpCoolDownPlanner(Matrix(SportRuleset.Boxing, SkillLevel.Beginner), 1, emphasis: emphasis).WarmUp("w", 5, TimeSpan.Zero)!;

        Assert.Multiple(() =>
        {
            Assert.That(warmUp.Duration, Is.EqualTo(TimeSpan.FromSeconds(seconds)));
            Assert.That(warmUp.Drills.Count(d => d.ExecutionMode == DrillExecutionMode.Conditioning), Is.EqualTo(5 - excluded));
            Assert.That(new WorkoutValidator().Validate(new WorkoutPlan("w", CombatSport.Boxing, "standard", WorkoutObjective.Technique, SkillLevel.Beginner,
                TrainingMode.HeavyBag, 5, [warmUp])).Issues.Where(i => i.Code == WorkoutIssueCode.IdleRoundTime), Is.Empty);
        });
    }

    [Test]
    public void WarmUp_WithNothingLeftToDo_IsLeftOut()
    {
        var nothing = Exercises.Concat(Catalog.InCategory(TechniqueCategory.Punch).Select(t => t.Id))
            .Aggregate(EmphasisProfile.Default, (p, id) => p.With(id, TechniqueEmphasis.Excluded));

        Assert.That(new WarmUpCoolDownPlanner(Matrix(SportRuleset.Boxing, SkillLevel.Beginner), 1, emphasis: nothing).WarmUp("w", 5, TimeSpan.Zero), Is.Null);
    }

    [Test]
    public void NoDrillRepeatingOneThingExceedsThirtySeconds()
    {
        foreach (var template in PureWorkoutTemplateCatalog.All)
        {
            foreach (var sport in Enum.GetValues<CombatSport>())
            {
                var preferences = new UserPreferences([sport], TrainingMode.HeavyBag);
                var plan = new WorkoutPlanner().Plan(PureWorkoutTemplateCatalog.ToRequest(template, preferences, seed: 4));
                var drills = new[] { plan.WarmUp }.Concat(plan.Rounds).Append(plan.CoolDown).Where(r => r is not null).SelectMany(r => r!.Drills);

                Assert.That(drills.Where(d => d.ExecutionMode != DrillExecutionMode.CalledCombination || d.IsFinisher).Select(d => d.Duration),
                    Has.All.LessThanOrEqualTo(TimeSpan.FromSeconds(30)), $"{template.Id}/{sport}");
                Assert.That(drills.Where(d => d.ExecutionMode is not (DrillExecutionMode.CalledCombination or DrillExecutionMode.Conditioning)), Is.Empty, $"{template.Id}/{sport}");
                Assert.That(new WorkoutValidator().Validate(plan).Issues, Is.Empty, $"{template.Id}/{sport}");
            }
        }
    }

    [Test]
    public void WarmUpExercises_NeverAppearInRounds()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var plan = new WorkoutPlanner().Plan(new WorkoutPlanRequest(CombatSport.MuayThai, SkillLevel.Advanced, WorkoutObjective.MixedConditioning,
                ProgressionStrategy.IndependentFocusRounds, 4, TimeSpan.FromMinutes(3), 6, seed));

            Assert.That(plan.Rounds.SelectMany(r => r.Drills).SelectMany(d => d.Techniques).Select(t => t.TechniqueId).Intersect(Exercises), Is.Empty);
        }
    }

    [Test]
    public void WarmUpAndCoolDown_AreDeterministicPerSeed()
    {
        var matrix = Matrix(SportRuleset.Boxing, SkillLevel.Intermediate);
        var a = new WarmUpCoolDownPlanner(matrix, 3).WarmUp("w", 5, TimeSpan.FromSeconds(20))!;
        var b = new WarmUpCoolDownPlanner(matrix, 3).WarmUp("w", 5, TimeSpan.FromSeconds(20))!;
        Assert.That(a, Is.EqualTo(b));
    }

    [Test]
    public void WarmUpAndCoolDown_NeverExceedWorkoutIntensityOrCaps()
    {
        var planner = new WarmUpCoolDownPlanner(Matrix(SportRuleset.Boxing, SkillLevel.Beginner), 1);
        Assert.That(planner.WarmUp("w", 1, TimeSpan.Zero)!.RelativeDifficulty, Is.EqualTo(1));
        Assert.That(planner.CoolDown("c", 1)!.RelativeDifficulty, Is.EqualTo(1));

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
                    Assert.That(planner.WarmUp("w", intensity, TimeSpan.Zero)!.Duration, Is.LessThanOrEqualTo(smallest.MaxWarmUp), $"{ruleset}@{skill}/{intensity}");
                    Assert.That(planner.CoolDown("c", intensity)!.Duration, Is.LessThanOrEqualTo(smallest.MaxCoolDown), $"{ruleset}@{skill}/{intensity}");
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
