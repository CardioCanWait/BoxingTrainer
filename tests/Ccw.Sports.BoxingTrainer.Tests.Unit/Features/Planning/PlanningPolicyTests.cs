using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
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
        var low = RestSchedulePolicy.RestAfterRound(WorkoutObjective.SpeedAndPower, 1, SkillLevel.Intermediate);
        var high = RestSchedulePolicy.RestAfterRound(WorkoutObjective.SpeedAndPower, 10, SkillLevel.Intermediate);
        Assert.That(high, Is.GreaterThan(low));

        Assert.That(RestSchedulePolicy.RestAfterRound(WorkoutObjective.SpeedAndPower, 5, SkillLevel.Beginner),
            Is.GreaterThan(RestSchedulePolicy.RestAfterRound(WorkoutObjective.SpeedAndPower, 5, SkillLevel.Advanced)));
        Assert.That(RestSchedulePolicy.RestAfterRound(WorkoutObjective.AerobicConditioning, 5, SkillLevel.Intermediate),
            Is.LessThan(RestSchedulePolicy.RestAfterRound(WorkoutObjective.SpeedAndPower, 5, SkillLevel.Intermediate)));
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

    private static readonly string[] Starters = ["light-bounce", "march-high-knees"];
    private static readonly string[] Mobility = ["arm-circles", "arm-swings", "wrist-circles", "torso-twists", "hip-circles", "knee-circles", "side-bends"];
    private static readonly string[] Strength = ["bodyweight-squats", "forward-lunges", "side-lunges", "inchworms"];
    private static readonly string[] Cardio = ["jumping-jacks", "high-knees", "butt-kicks", "side-shuffles", "imaginary-jump-rope"];
    private static readonly string[] Exercises = [.. Starters, .. Mobility, .. Strength, .. Cardio];

    private static string[] Ids(RoundPlan block) => [.. block.Drills.Select(d => d.Techniques.Single().TechniqueId)];

    private static EmphasisProfile Without(IEnumerable<string> ids) =>
        ids.Aggregate(EmphasisProfile.Default, (p, id) => p.With(id, TechniqueEmphasis.Excluded));

    private static IEnumerable<string> CoolDownPool => Catalog.InCategory(TechniqueCategory.CoolDown).Where(t => !t.IsAuthoredOnly).Select(t => t.Id);

    [Test]
    public void WarmUp_IsThreeMinutesOfExercisesFromTheGroupsInTheirOrder()
    {
        var matrix = Matrix(SportRuleset.MuayThai, SkillLevel.Advanced);
        for (var seed = 0; seed < 30; seed++)
        {
            var warmUp = new WarmUpCoolDownPlanner(matrix, seed).WarmUp("w", 8, TimeSpan.FromSeconds(20))!;
            var ids = Ids(warmUp);

            Assert.That(warmUp.Duration, Is.EqualTo(TimeSpan.FromMinutes(3)));
            Assert.That(ids, Has.Length.EqualTo(6).And.Unique);
            Assert.That(Starters, Does.Contain(ids[0]));
            Assert.That(ids[1..3], Is.SubsetOf(Mobility));
            Assert.That(Strength, Does.Contain(ids[3]));
            Assert.That(ids[4..], Is.SubsetOf(Cardio));
            Assert.That(ids.Select(id => Array.IndexOf(Exercises, id)), Is.Ordered);
            Assert.That(warmUp.Drills.Select(d => (d.ExecutionMode, d.Duration)), Has.All.EqualTo((DrillExecutionMode.Conditioning, TimeSpan.FromSeconds(30))));
        }
    }

    [Test]
    public void WarmUp_VariesWithTheSeedAndUsesEveryExercise()
    {
        var matrix = Matrix(SportRuleset.Boxing, SkillLevel.Beginner);
        var picks = Enumerable.Range(0, 200).Select(seed => Ids(new WarmUpCoolDownPlanner(matrix, seed).WarmUp("w", 5, TimeSpan.Zero)!)).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(picks.Select(p => string.Join(',', p)).Distinct().Count(), Is.GreaterThan(100));
            Assert.That(picks.SelectMany(p => p).Distinct(), Is.EquivalentTo(Exercises));
            Assert.That(Ids(new WarmUpCoolDownPlanner(matrix, 9).WarmUp("w", 5, TimeSpan.Zero)!), Is.EqualTo(picks[9]), "the same seed, the same warm-up");
        });
    }

    [TestCase(1, 4)]
    [TestCase(6, 4)]
    [TestCase(7, 6)]
    [TestCase(10, 6)]
    public void CoolDown_IsCalmExercisesClosedByDeepBreathing(int intensity, int exercises)
    {
        var order = CoolDownPool.ToList();
        for (var seed = 0; seed < 30; seed++)
        {
            var coolDown = new WarmUpCoolDownPlanner(Matrix(SportRuleset.KickboxingK1, SkillLevel.Advanced), seed).CoolDown("c", intensity)!;
            var ids = Ids(coolDown);

            Assert.That(coolDown.Duration, Is.EqualTo(TimeSpan.FromSeconds(30 * exercises)));
            Assert.That(ids, Has.Length.EqualTo(exercises).And.Unique);
            Assert.That(ids[^1], Is.EqualTo("deep-breathing"));
            Assert.That(ids.Select(id => order.IndexOf(id)), Is.Ordered, "standing exercises come before floor ones");
            Assert.That(coolDown.Drills.SelectMany(d => d.Techniques).Select(t => t.Category), Has.All.EqualTo(TechniqueCategory.CoolDown));
            Assert.That(coolDown.Drills.Select(d => (d.ExecutionMode, d.Duration)), Has.All.EqualTo((DrillExecutionMode.Conditioning, TimeSpan.FromSeconds(30))));
        }
    }

    [Test]
    public void CoolDown_VariesWithTheSeedAndUsesTheWholePool()
    {
        var matrix = Matrix(SportRuleset.Boxing, SkillLevel.Beginner);
        var picks = Enumerable.Range(0, 200).Select(seed => Ids(new WarmUpCoolDownPlanner(matrix, seed).CoolDown("c", 5)!)).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(picks.Select(p => string.Join(',', p)).Distinct().Count(), Is.GreaterThan(50));
            Assert.That(picks.SelectMany(p => p).Distinct(), Is.EquivalentTo(CoolDownPool));
        });
    }

    [Test]
    public void CoolDown_HonoursExclusions()
    {
        var matrix = Matrix(SportRuleset.Boxing, SkillLevel.Beginner);
        var withoutBreathing = new WarmUpCoolDownPlanner(matrix, 1, emphasis: Without(["deep-breathing", "plank"])).CoolDown("c", 5)!;
        var twoLeft = new WarmUpCoolDownPlanner(matrix, 1, emphasis: Without(CoolDownPool.Except(["plank", "cat-cow"]))).CoolDown("c", 5)!;

        Assert.Multiple(() =>
        {
            Assert.That(Ids(withoutBreathing), Has.Length.EqualTo(4).And.No.Member("plank").And.No.Member("deep-breathing"));
            Assert.That(Ids(twoLeft), Is.EqualTo(new[] { "plank", "cat-cow" }));
            Assert.That(twoLeft.Duration, Is.EqualTo(TimeSpan.FromSeconds(60)));
            Assert.That(new WarmUpCoolDownPlanner(matrix, 1, emphasis: Without(CoolDownPool)).CoolDown("c", 5), Is.Null);
        });
    }

    [TestCase(30)]
    [TestCase(180)]
    [TestCase(300)]
    [TestCase(540)]
    [TestCase(900)]
    public void WarmUp_LastsExactlyTheSetLength_FilledWithExercises(int seconds)
    {
        var length = TimeSpan.FromSeconds(seconds);
        var warmUp = new WarmUpCoolDownPlanner(Matrix(SportRuleset.Boxing, SkillLevel.Beginner), 4).WarmUp("w", 5, TimeSpan.Zero, length)!;
        var ids = Ids(warmUp);

        Assert.Multiple(() =>
        {
            Assert.That(warmUp.Duration, Is.EqualTo(length));
            Assert.That(warmUp.Drills.Select(d => d.Duration), Has.All.EqualTo(TimeSpan.FromSeconds(30)));
            Assert.That(ids, Has.Length.EqualTo(seconds / 30));
            Assert.That(ids.Distinct().Count(), Is.EqualTo(Math.Min(seconds / 30, Exercises.Length)), "repeats only when there are too few exercises");
            Assert.That(WarmUpCoolDownPlanner.WarmUpDuration(SkillLevel.Beginner, 5, length: length), Is.EqualTo(length));
        });
    }

    [TestCase(0)]
    [TestCase(-30)]
    [TestCase(200)]
    public void WarmUp_RefusesALengthThatIsNotWholeExercises(int seconds) =>
        Assert.Throws<DomainValidationException>(() => WarmUpCoolDownPlanner.WarmUpDuration(SkillLevel.Beginner, 5, length: TimeSpan.FromSeconds(seconds)));

    [Test]
    public void WarmUp_KeepsItsLength_WhenAGroupIsExcluded()
    {
        var warmUp = new WarmUpCoolDownPlanner(Matrix(SportRuleset.Boxing, SkillLevel.Beginner), 1, emphasis: Without(Mobility.Skip(1).Concat(Strength)))
            .WarmUp("w", 5, TimeSpan.Zero)!;

        Assert.Multiple(() =>
        {
            Assert.That(warmUp.Duration, Is.EqualTo(TimeSpan.FromMinutes(3)));
            Assert.That(Ids(warmUp), Is.Unique);
            Assert.That(Ids(warmUp), Does.Contain("arm-circles"));
            Assert.That(Ids(warmUp).Intersect(Strength.Concat(Mobility.Skip(1))), Is.Empty);
            Assert.That(new WorkoutValidator().Validate(new WorkoutPlan("w", CombatSport.Boxing, "standard", WorkoutObjective.Technique, SkillLevel.Beginner,
                TrainingMode.HeavyBag, 5, [warmUp])).Issues.Where(i => i.Code == WorkoutIssueCode.IdleRoundTime), Is.Empty);
        });
    }

    [Test]
    public void WarmUp_RepeatsWhatIsLeft_WhenTooFewExercisesRemain()
    {
        var warmUp = new WarmUpCoolDownPlanner(Matrix(SportRuleset.Boxing, SkillLevel.Beginner), 1, emphasis: Without(Exercises.Except(["arm-circles", "high-knees"])))
            .WarmUp("w", 5, TimeSpan.Zero)!;

        Assert.Multiple(() =>
        {
            Assert.That(warmUp.Duration, Is.EqualTo(TimeSpan.FromMinutes(3)));
            Assert.That(Ids(warmUp), Is.EqualTo(Enumerable.Repeat(new[] { "arm-circles", "high-knees" }, 3).SelectMany(pass => pass)));
        });
    }

    [Test]
    public void WarmUp_WithNothingLeftToDo_IsLeftOut() =>
        Assert.That(new WarmUpCoolDownPlanner(Matrix(SportRuleset.Boxing, SkillLevel.Beginner), 1, emphasis: Without(Exercises)).WarmUp("w", 5, TimeSpan.Zero), Is.Null);

    [Test]
    public void NoDrillRepeatingOneThingExceedsThirtySeconds()
    {
        foreach (var template in PureWorkoutTemplateCatalog.All)
        {
            foreach (var sport in Enum.GetValues<CombatSport>())
            {
                var preferences = new UserPreferences([sport], TrainingMode.HeavyBag);
                var plan = new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(PureWorkoutTemplateCatalog.ToOptions(template, preferences), 4));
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
            var plan = new WorkoutPlanner().Plan(new WorkoutPlanRequest(CombatSport.MuayThai, SkillLevel.Advanced, WorkoutObjective.AerobicConditioning,
                ProgressionStrategy.IndependentFocusRounds, 4, TimeSpan.FromMinutes(3), 6, seed));

            Assert.That(plan.Rounds.SelectMany(r => r.Drills).SelectMany(d => d.Techniques).Select(t => t.TechniqueId).Intersect(Exercises.Concat(CoolDownPool)), Is.Empty);
        }
    }

    [Test]
    public void WarmUpAndCoolDown_AreDeterministicPerSeed()
    {
        var matrix = Matrix(SportRuleset.Boxing, SkillLevel.Intermediate);
        var a = new WarmUpCoolDownPlanner(matrix, 3).WarmUp("w", 5, TimeSpan.FromSeconds(20))!;
        var b = new WarmUpCoolDownPlanner(matrix, 3).WarmUp("w", 5, TimeSpan.FromSeconds(20))!;
        Assert.That(a, Is.EqualTo(b));
        Assert.That(new WarmUpCoolDownPlanner(matrix, 3).CoolDown("c", 5), Is.EqualTo(new WarmUpCoolDownPlanner(matrix, 3).CoolDown("c", 5)));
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
        Assert.Throws<DomainValidationException>(() => Make(2, TimeSpan.FromMinutes(3), objectives: [WorkoutObjective.SpeedAndPower]));
        Assert.Throws<DomainValidationException>(() => Make(2, TimeSpan.FromMinutes(3), ProgressionStrategy.TechnicalProgression, [WorkoutObjective.SpeedAndPower, WorkoutObjective.Technique]));
        Assert.That(Make(2, TimeSpan.FromMinutes(3), objectives: [WorkoutObjective.SpeedAndPower, WorkoutObjective.Technique]).RoundObjectives, Has.Length.EqualTo(2));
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
