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
        var plan = Planner.Plan(Request(rounds: 4, minutes: 3, objective: WorkoutObjective.Power, intensity: 7));

        Assert.That(plan.WarmUp, Is.Not.Null);
        Assert.That(plan.CoolDown, Is.Not.Null);
        Assert.That(plan.WarmUp!.RestAfter, Is.EqualTo(RestSchedulePolicy.TransitionRest));
        var expected = RestSchedulePolicy.RestAfterRound(WorkoutObjective.Power, 7, SkillLevel.Intermediate);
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
    public void IndependentRounds_FollowTheirOwnThemes()
    {
        var plan = Planner.Plan(Request(CombatSport.Kickboxing, rounds: 5, rulesetId: "k-1", minutes: 4));

        Assert.That(Ids(plan.Rounds[0]).Distinct(), Is.SubsetOf(new[] { "jab", "cross", "body-jab", "body-cross" }));
        Assert.That(Ids(plan.Rounds[0]), Does.Contain("jab").And.Contain("cross"));
        Assert.That(Ids(plan.Rounds[1]).Select(id => Catalog.Get(id).Category).Distinct(), Is.EqualTo(new[] { TechniqueCategory.Punch }));
        Assert.That(Ids(plan.Rounds[2]).Select(id => Catalog.Get(id).Category), Does.Contain(TechniqueCategory.Kick));
        Assert.That(Ids(plan.Rounds[3]).Select(id => Catalog.Get(id).Category), Does.Contain(TechniqueCategory.Defense));
    }

    [Test]
    public void IndependentRounds_UnderBoxingRulesNeverContainKicks()
    {
        var plan = Planner.Plan(Request(rounds: 8, minutes: 3));
        Assert.That(plan.Rounds.SelectMany(Ids).Select(id => Catalog.Get(id).Category), Does.Not.Contain(TechniqueCategory.Kick));
    }

    [Test]
    public void IndependentRounds_UseExplicitObjectivesPerRound()
    {
        WorkoutObjective[] objectives = [WorkoutObjective.Technique, WorkoutObjective.SpeedAndExplosiveness, WorkoutObjective.HighIntensityConditioning];
        var plan = Planner.Plan(Request(rounds: 3, roundObjectives: objectives));
        Assert.That(plan.Rounds.Select(r => r.Focus), Is.EqualTo(objectives));
        AssertLegal(plan);
    }

    [Test]
    public void TechnicalProgression_IntroducesAndReinforcesTechniquesAcrossRounds()
    {
        var plan = Planner.Plan(Request(strategy: ProgressionStrategy.TechnicalProgression, rounds: 6, minutes: 4, objective: WorkoutObjective.FightOriented));

        Assert.That(Ids(plan.Rounds[0]).Distinct(), Is.SubsetOf(new[] { "jab", "cross", "body-jab", "body-cross" }));
        Assert.That(Ids(plan.Rounds[1]).Select(id => Catalog.Get(id).Category).Distinct(), Is.EqualTo(new[] { TechniqueCategory.Punch }));
        Assert.That(Ids(plan.Rounds[1]).Any(id => id.Contains("hook", StringComparison.Ordinal) || id.Contains("uppercut", StringComparison.Ordinal)), Is.True);
        Assert.That(Ids(plan.Rounds[2]).Select(id => Catalog.Get(id).Category), Does.Contain(TechniqueCategory.Defense));
        // The combine round repeats the hook introduced in round 2 and the defence from round 3.
        var combine = Ids(plan.Rounds[3]).ToList();
        Assert.That(combine.Intersect(Ids(plan.Rounds[1])).Any(id => Catalog.Get(id).Category == TechniqueCategory.Punch), Is.True);
        Assert.That(combine.Select(id => Catalog.Get(id).Category), Does.Contain(TechniqueCategory.Defense));
        Assert.That(plan.Rounds.Select(r => r.RelativeDifficulty), Is.Ordered);
        Assert.That(plan.Rounds[5].RelativeDifficulty, Is.GreaterThan(plan.Rounds[0].RelativeDifficulty));
        AssertLegal(plan);
    }

    [Test]
    public void TechnicalProgression_KeepsRevisitingEarlierTechniquesAndRestsByRoundIntensity()
    {
        var plan = Planner.Plan(Request(strategy: ProgressionStrategy.TechnicalProgression, rounds: 6, minutes: 5, intensity: 6, objective: WorkoutObjective.Power));

        foreach (var index in new[] { 3, 4 })
        {
            Assert.That(Ids(plan.Rounds[index]), Does.Contain("jab").And.Contain("cross"), $"round {index + 1}");
        }

        var hooks = Ids(plan.Rounds[1]).Where(id => id.Contains("hook", StringComparison.Ordinal) || id.Contains("uppercut", StringComparison.Ordinal)).Distinct().ToList();
        Assert.That(hooks, Is.Not.Empty);
        foreach (var index in new[] { 3, 4, 5 })
        {
            Assert.That(Ids(plan.Rounds[index]).Intersect(hooks), Is.Not.Empty, $"round {index + 1} reinforces the hook");
            Assert.That(Ids(plan.Rounds[index]).Select(id => Catalog.Get(id).Category), Does.Contain(TechniqueCategory.Defense), $"round {index + 1} reinforces defence");
        }

        foreach (var round in plan.Rounds.Take(5))
        {
            Assert.That(round.RestAfter, Is.EqualTo(RestSchedulePolicy.RestAfterRound(round.Focus, round.RelativeDifficulty, SkillLevel.Intermediate)));
        }

        Assert.That(plan.Rounds[0].RestAfter, Is.Not.EqualTo(plan.Rounds[4].RestAfter));
    }

    [Test]
    public void TechnicalProgression_EndsWithShortSpeedFinisher()
    {
        var plan = Planner.Plan(Request(strategy: ProgressionStrategy.TechnicalProgression, rounds: 6, minutes: 3));
        var finisher = plan.Rounds[^1].Drills[^1];
        Assert.That(finisher.IsFinisher, Is.True);
        Assert.That(finisher.Duration, Is.EqualTo(TimeSpan.FromSeconds(15)));
        Assert.That(plan.Rounds[..^1].SelectMany(r => r.Drills).Any(d => d.IsFinisher), Is.False);
        Assert.That(plan.Rounds[^1].Duration, Is.EqualTo(TimeSpan.FromMinutes(3)));
        Assert.That(plan.Rounds.All(r => r.Intervals is null), Is.True);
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
    public void TechnicalProgression_WithoutAvailableFinisher_KeepsTheRequestedRoundLength()
    {
        var emphasis = EmphasisProfile.Default.With("cross", TechniqueEmphasis.Excluded);
        var plan = Planner.Plan(Request(strategy: ProgressionStrategy.TechnicalProgression, rounds: 6, minutes: 3, emphasis: emphasis));

        Assert.That(plan.Rounds.Select(r => r.Duration), Is.All.EqualTo(TimeSpan.FromMinutes(3)));
        Assert.That(plan.Rounds.SelectMany(r => r.Drills).Any(d => d.IsFinisher), Is.False);
        AssertLegal(plan);
    }

    [Test]
    public void DisallowingConditioning_KeepsConditioningExercisesOut()
    {
        foreach (var strategy in Enum.GetValues<ProgressionStrategy>())
        {
            var plan = Planner.Plan(Request(strategy: strategy, rounds: 6, objective: WorkoutObjective.MixedConditioning, allowConditioning: false));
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
            var plan = Planner.Plan(new WorkoutPlanRequest(CombatSport.MuayThai, SkillLevel.Advanced, WorkoutObjective.Power, strategy, 6, TimeSpan.FromSeconds(30), 9, 3));
            AssertLegal(plan);
        }
    }
}
