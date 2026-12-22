using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Planning;

[TestFixture]
public sealed class WorkoutPlannerTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;
    private static readonly WorkoutPlanner Planner = new();

    private static WorkoutPlanRequest Request(
        CombatSport sport = CombatSport.Boxing,
        SkillLevel skill = SkillLevel.Intermediate,
        ProgressionStrategy strategy = ProgressionStrategy.IndependentFocusRounds,
        int rounds = 5,
        int minutes = 3,
        int intensity = 5,
        int seed = 11,
        WorkoutObjective objective = WorkoutObjective.Technique,
        string? rulesetId = null,
        bool warmUp = true,
        bool coolDown = true,
        EmphasisProfile? emphasis = null,
        bool allowConditioning = true,
        IEnumerable<WorkoutObjective>? roundObjectives = null) =>
        new(sport, skill, objective, strategy, rounds, TimeSpan.FromMinutes(minutes), intensity, seed, rulesetId, TrainingMode.HeavyBag, warmUp, coolDown, emphasis, allowConditioning, roundObjectives);

    private static readonly string[] BackStrikes = ["lead-back-fist", "rear-back-fist", "lead-back-kick", "rear-back-kick"];

    /// <summary>Plans six-round advanced workouts over several seeds and returns the back strikes each round calls.</summary>
    private static IEnumerable<string[]> BackStrikeRounds(CombatSport sport, SkillLevel skill, ProgressionStrategy strategy) =>
        Enumerable.Range(0, 20).SelectMany(seed => Planner.Plan(Request(sport, skill, strategy, rounds: 6, seed: seed)).Rounds
            .Select((round, index) => new[] { index.ToString(), string.Join(' ', Ids(round).Where(BackStrikes.Contains)) }));

    [Test]
    public void Plan_CallsBackStrikesOnlyInTheLastThirdOfAnAdvancedWorkout(
        [Values(CombatSport.Kickboxing, CombatSport.MuayThai)] CombatSport sport, [Values] ProgressionStrategy strategy)
    {
        var rounds = BackStrikeRounds(sport, SkillLevel.Advanced, strategy).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(rounds.Where(r => int.Parse(r[0]) < 4).Select(r => r[1]), Has.All.Empty);
            Assert.That(rounds.Where(r => int.Parse(r[0]) >= 4).SelectMany(r => r[1].Split(' ', StringSplitOptions.RemoveEmptyEntries)).Distinct(),
                Does.Contain("rear-back-fist").And.Contain("rear-back-kick"));
        });
    }

    [Test]
    public void Plan_PlacesAMandatoryBackStrikeInEveryRound()
    {
        var mandatory = EmphasisProfile.Default.With("rear-back-fist", TechniqueEmphasis.Mandatory);
        var plan = Planner.Plan(Request(CombatSport.Kickboxing, SkillLevel.Advanced, rounds: 6, emphasis: mandatory));

        Assert.That(plan.Rounds.Select(round => Ids(round).Contains("rear-back-fist")), Has.All.True);
    }

    [Test]
    public void Plan_NeverCallsBackStrikesBelowAdvancedOrInBoxing()
    {
        var rounds = BackStrikeRounds(CombatSport.Kickboxing, SkillLevel.Intermediate, ProgressionStrategy.IndependentFocusRounds)
            .Concat(BackStrikeRounds(CombatSport.Boxing, SkillLevel.Advanced, ProgressionStrategy.IndependentFocusRounds));

        Assert.That(rounds.Select(r => r[1]), Has.All.Empty);
    }

    private static IEnumerable<string> Ids(RoundPlan round) => round.Drills.SelectMany(d => d.Techniques).Select(t => t.TechniqueId);

    private static void AssertLegal(WorkoutPlan plan)
    {
        var ruleset = SportRuleset.Find(plan.Sport, plan.RulesetId)!;
        var matrix = TransitionMatrix.Create(Catalog, ruleset, plan.SkillLevel);
        var validator = new SequenceValidator(matrix);
        var blocks = new[] { plan.WarmUp }.Concat(plan.Rounds).Append(plan.CoolDown).Where(r => r is not null).Select(r => r!);
        foreach (var drill in blocks.SelectMany(r => r.Drills))
        {
            var result = validator.Validate(drill.Techniques.Select(t => t.TechniqueId), Catalog);
            Assert.That(result.IsValid, Is.True, $"{plan.Id}/{drill.Id}: {string.Join(">", drill.Techniques.Select(t => t.TechniqueId))}");
        }

        Assert.That(plan.TotalDuration, Is.LessThanOrEqualTo(WorkoutDurationCaps.Default.MaxWorkout));
    }

    public static IEnumerable<TestCaseData> Scenarios()
    {
        foreach (var ruleset in SportRuleset.All)
        {
            foreach (var skill in Enum.GetValues<SkillLevel>())
            {
                foreach (var strategy in Enum.GetValues<ProgressionStrategy>())
                {
                    yield return new TestCaseData(ruleset, skill, strategy).SetName($"{ruleset}@{skill}/{strategy}");
                }
            }
        }
    }

    [TestCaseSource(nameof(Scenarios))]
    public void Plan_ProducesLegalWorkoutsForEveryObjective(SportRuleset ruleset, SkillLevel skill, ProgressionStrategy strategy)
    {
        foreach (var objective in Enum.GetValues<WorkoutObjective>())
        {
            foreach (var rounds in new[] { 1, 2, 4, 6, 8 })
            {
                var plan = Planner.Plan(Request(ruleset.Sport, skill, strategy, rounds, 3, 6, 5, objective, ruleset.Id));
                Assert.That(plan.Rounds, Has.Length.EqualTo(rounds));
                AssertLegal(plan);
            }
        }
    }

    [Test]
    public void Plan_IsDeterministicAndSeedSensitive()
    {
        Assert.That(Planner.Plan(Request(seed: 4)), Is.EqualTo(Planner.Plan(Request(seed: 4))));
        Assert.That(Planner.Plan(Request(seed: 4)), Is.Not.EqualTo(Planner.Plan(Request(seed: 5))));
        Assert.That(Planner.Plan(Request(strategy: ProgressionStrategy.TechnicalProgression, seed: 4)),
            Is.EqualTo(Planner.Plan(Request(strategy: ProgressionStrategy.TechnicalProgression, seed: 4))));
    }

    [Test]
    public void Plan_PlacesWarmUpCoolDownAndRestsAccordingToPolicy()
    {
        var plan = Planner.Plan(Request(rounds: 4, minutes: 3, objective: WorkoutObjective.SpeedAndPower, intensity: 7));

        Assert.That(plan.WarmUp, Is.Not.Null);
        Assert.That(plan.CoolDown, Is.Not.Null);
        Assert.That(plan.WarmUp!.RestAfter, Is.EqualTo(RestSchedulePolicy.TransitionRest));
        var expected = RestSchedulePolicy.RestAfterRound(WorkoutObjective.SpeedAndPower, 7, SkillLevel.Intermediate);
        Assert.That(plan.Rounds.Take(3).Select(r => r.RestAfter), Is.All.EqualTo(expected));
        Assert.That(plan.Rounds[^1].RestAfter, Is.EqualTo(RestSchedulePolicy.TransitionRest));
        Assert.That(plan.CoolDown!.RestAfter, Is.EqualTo(TimeSpan.Zero));
        Assert.That(plan.Rounds.Select(r => r.Duration), Is.All.EqualTo(TimeSpan.FromMinutes(3)));
    }

    [Test]
    public void Plan_WithoutWarmUpAndCoolDown_EndsWithoutRest()
    {
        var plan = Planner.Plan(Request(rounds: 3, warmUp: false, coolDown: false));
        Assert.That(plan.WarmUp, Is.Null);
        Assert.That(plan.CoolDown, Is.Null);
        Assert.That(plan.Rounds[^1].RestAfter, Is.EqualTo(TimeSpan.Zero));
        var restTotal = plan.Rounds.Take(2).Aggregate(TimeSpan.Zero, (sum, r) => sum + r.RestAfter);
        Assert.That(plan.TotalDuration, Is.EqualTo(TimeSpan.FromMinutes(9) + restTotal));
    }

    [Test]
    public void EveryRound_IsACalledFlowEndingInAThirtySecondFinisher()
    {
        foreach (var strategy in Enum.GetValues<ProgressionStrategy>())
        {
            var plan = Planner.Plan(Request(CombatSport.Kickboxing, strategy: strategy, rounds: 4, rulesetId: "k-1"));

            Assert.Multiple(() =>
            {
                Assert.That(plan.Rounds.SelectMany(r => r.Drills).Select(d => d.ExecutionMode), Has.All.EqualTo(DrillExecutionMode.CalledCombination));
                Assert.That(plan.Rounds.Select(r => r.Drills[^1].IsFinisher), Has.All.True);
                Assert.That(plan.Rounds.Select(r => r.Drills[^1].Duration), Has.All.EqualTo(TimeSpan.FromSeconds(30)));
                Assert.That(plan.Rounds.SelectMany(r => r.Drills.SkipLast(1)).Select(d => d.IsFinisher), Has.All.False);
                Assert.That(plan.Rounds.Select(r => r.Intervals), Has.All.Null);
            });
        }
    }

    [Test]
    public void FirstRound_UsesKicksTooWithShorterCombinations()
    {
        var plan = Planner.Plan(Request(CombatSport.Kickboxing, rounds: 3, rulesetId: "k-1"));

        Assert.Multiple(() =>
        {
            Assert.That(Ids(plan.Rounds[0]).Select(id => Catalog.Get(id).Category), Does.Contain(TechniqueCategory.Kick));
            Assert.That(plan.Rounds[0].Drills.Max(d => d.Techniques.Length), Is.LessThanOrEqualTo(4));
        });
    }

    [Test]
    public void Plan_IsDeterministic() => Assert.That(Planner.Plan(Request(seed: 5)), Is.EqualTo(Planner.Plan(Request(seed: 5))));

    [Test]
    public void IndependentRounds_UnderBoxingRulesNeverContainKicks()
    {
        var plan = Planner.Plan(Request(rounds: 8, minutes: 3));
        Assert.That(plan.Rounds.SelectMany(Ids).Select(id => Catalog.Get(id).Category), Does.Not.Contain(TechniqueCategory.Kick));
    }

    [Test]
    public void IndependentRounds_UseExplicitObjectivesPerRound()
    {
        WorkoutObjective[] objectives = [WorkoutObjective.Technique, WorkoutObjective.SpeedAndPower, WorkoutObjective.HighIntensityIntervalTraining];
        var plan = Planner.Plan(Request(rounds: 3, roundObjectives: objectives));
        Assert.That(plan.Rounds.Select(r => r.Focus), Is.EqualTo(objectives));
        AssertLegal(plan);
    }

    [Test]
    public void TechnicalProgression_RaisesTheIntensityAcrossRounds()
    {
        var plan = Planner.Plan(Request(strategy: ProgressionStrategy.TechnicalProgression, rounds: 6, minutes: 4, objective: WorkoutObjective.Technique));

        Assert.That(plan.Rounds.Select(r => r.RelativeDifficulty), Is.Ordered);
        Assert.That(plan.Rounds[5].RelativeDifficulty, Is.GreaterThan(plan.Rounds[0].RelativeDifficulty));
        AssertLegal(plan);
    }

    [Test]
    public void TechnicalProgression_RestsByRoundIntensity()
    {
        var plan = Planner.Plan(Request(strategy: ProgressionStrategy.TechnicalProgression, rounds: 6, minutes: 5, intensity: 6, objective: WorkoutObjective.SpeedAndPower));

        Assert.That(plan.Rounds[0].RestAfter, Is.Not.EqualTo(plan.Rounds[4].RestAfter));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(12)]
    public void TechnicalProgression_HandlesAnyRoundCount(int rounds)
    {
        var plan = Planner.Plan(Request(strategy: ProgressionStrategy.TechnicalProgression, rounds: rounds, minutes: 2));
        Assert.That(plan.Rounds, Has.Length.EqualTo(rounds));
        Assert.That(plan.Rounds.Select(r => r.RelativeDifficulty), Is.Ordered);
        AssertLegal(plan);
    }

    [Test]
    public void UserEmphasis_IsHonouredInEveryRound()
    {
        var emphasis = EmphasisProfile.Default.With("cross", TechniqueEmphasis.Excluded).With("rear-hook", TechniqueEmphasis.Mandatory);
        foreach (var strategy in Enum.GetValues<ProgressionStrategy>())
        {
            var plan = Planner.Plan(Request(strategy: strategy, rounds: 4, minutes: 4, emphasis: emphasis));
            foreach (var round in plan.Rounds)
            {
                Assert.That(Ids(round), Does.Not.Contain("cross"));
                Assert.That(Ids(round), Does.Contain("rear-hook"));
            }
        }
    }

    [Test]
    public void DisallowingConditioning_KeepsConditioningExercisesOut()
    {
        foreach (var strategy in Enum.GetValues<ProgressionStrategy>())
        {
            var plan = Planner.Plan(Request(strategy: strategy, rounds: 6, objective: WorkoutObjective.AerobicConditioning, allowConditioning: false));
            Assert.That(plan.Rounds.SelectMany(Ids).Select(id => Catalog.Get(id).Category), Does.Not.Contain(TechniqueCategory.Conditioning));
        }
    }

    [Test]
    public void Plan_RecordsGeneratorMetadata()
    {
        var plan = Planner.Plan(Request(seed: 99), "my-plan");
        Assert.That(plan.Id, Is.EqualTo("my-plan"));
        Assert.That(plan.GeneratorVersion, Is.EqualTo(WorkoutPlanner.GeneratorVersionTag));
        Assert.That(plan.RandomSeed, Is.EqualTo(99));
        Assert.That(plan.RulesetId, Is.EqualTo(SportRuleset.Boxing.Id));
        Assert.That(Planner.Plan(Request(seed: 99)).Id, Is.EqualTo("plan-boxing-standard-independentfocusrounds-99"));
    }

    [Test]
    public void Plan_RejectsUnknownRulesetAndOverlongWorkouts()
    {
        Assert.Throws<DomainValidationException>(() => Planner.Plan(Request(rulesetId: "nope")));
        Assert.Throws<DomainValidationException>(() => Planner.Plan(Request(rounds: 20, minutes: 6)));
        Assert.Throws<DomainValidationException>(() => Planner.Plan(Request(emphasis: EmphasisProfile.Default.With("nope", TechniqueEmphasis.Mandatory))));
    }

    [Test]
    public void Plan_WorksForShortRounds()
    {
        foreach (var strategy in Enum.GetValues<ProgressionStrategy>())
        {
            var plan = Planner.Plan(new WorkoutPlanRequest(CombatSport.MuayThai, SkillLevel.Advanced, WorkoutObjective.SpeedAndPower, strategy, 6, TimeSpan.FromSeconds(30), 9, 3));
            AssertLegal(plan);
        }
    }
}
