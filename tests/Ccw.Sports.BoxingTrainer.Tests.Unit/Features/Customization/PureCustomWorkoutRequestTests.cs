using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Customization;

/// <summary>The customization conversion must clamp unreasonable choices, honour restrictions and rest, and always produce a plannable request.</summary>
[TestFixture]
public sealed class PureCustomWorkoutRequestTests
{
    private static CustomWorkoutOptions Options(
        int rounds = 4, double roundMinutes = 3, int restSeconds = 60, WorkoutObjective objective = WorkoutObjective.MixedConditioning, params RestrictableCategory[] restrictions) =>
        new(CombatSport.Kickboxing, TrainingMode.Shadowboxing, objective, SkillLevel.Intermediate, 5, rounds, TimeSpan.FromMinutes(roundMinutes), TimeSpan.FromSeconds(restSeconds), [.. restrictions], []);

    [Test]
    public void Clamp_PullsEveryNumberIntoTheOfferedRanges()
    {
        var clamped = PureCustomWorkoutRequest.Clamp(Options(rounds: 99, roundMinutes: 40, restSeconds: 7) with { Intensity = 99 });

        Assert.That(clamped.RoundCount, Is.EqualTo(PureCustomWorkoutRequest.MaxRounds));
        Assert.That(clamped.RoundDuration, Is.EqualTo(TimeSpan.FromMinutes(PureCustomWorkoutRequest.MaxRoundMinutes)));
        Assert.That(clamped.Rest, Is.EqualTo(TimeSpan.FromSeconds(PureCustomWorkoutRequest.MinRestSeconds)));
        Assert.That(clamped.Intensity, Is.EqualTo(RoundPlan.MaxDifficulty));
    }

    [TestCase(1, 1, 15)]
    [TestCase(4, 3, 60)]
    [TestCase(12, 5, 120)]
    public void TotalMinutes_MatchesTheLengthOfThePlannedWorkout(int rounds, int roundMinutes, int restSeconds)
    {
        var options = PureCustomWorkoutRequest.Clamp(Options(rounds, roundMinutes, restSeconds));
        var planned = PureWorkoutRestOverride.Apply(new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(options, 4)), options.Rest);

        Assert.That(PureCustomWorkoutRequest.TotalMinutes(options), Is.EqualTo((int)Math.Round(planned.TotalDuration.TotalMinutes, MidpointRounding.AwayFromZero)));
    }

    [Test]
    public void RestrictedTechniqueIds_ListsOnlyTheRestrictedFamilies()
    {
        var ids = PureCustomWorkoutRequest.RestrictedTechniqueIds([RestrictableCategory.Kicks, RestrictableCategory.Knees]);

        Assert.That(ids, Is.Not.Empty);
        Assert.That(ids.Select(id => TechniqueCatalog.Default.Get(id).Category).Distinct(),
            Is.EquivalentTo(new[] { TechniqueCategory.Kick, TechniqueCategory.Knee }));
    }

    [Test]
    public void Plan_WithKickRestriction_ContainsNoKicks()
    {
        var request = PureCustomWorkoutRequest.ToRequest(Options(restrictions: RestrictableCategory.Kicks), seed: 3);

        var plan = new WorkoutPlanner().Plan(request);

        var categories = plan.Rounds.SelectMany(r => r.Drills).SelectMany(d => d.Techniques).Select(t => TechniqueCatalog.Default.Get(t.TechniqueId).Category);
        Assert.That(categories, Does.Not.Contain(TechniqueCategory.Kick));
    }

    [TestCase(WorkoutObjective.Technique)]
    [TestCase(WorkoutObjective.Coordination)]
    [TestCase(WorkoutObjective.SpeedAndExplosiveness)]
    [TestCase(WorkoutObjective.Power)]
    [TestCase(WorkoutObjective.AerobicConditioning)]
    [TestCase(WorkoutObjective.HighIntensityConditioning)]
    [TestCase(WorkoutObjective.FightOriented)]
    [TestCase(WorkoutObjective.MixedConditioning)]
    public void Plan_EveryObjectiveAtTheLimits_IsValid(WorkoutObjective objective)
    {
        foreach (var options in new[] { Options(1, 1, 15, objective), Options(12, 5, 120, objective), Options(4, 3, 60, objective, RestrictableCategory.Kicks, RestrictableCategory.Knees, RestrictableCategory.Elbows) })
        {
            var plan = new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(options, 11));
            Assert.That(new WorkoutValidator().Validate(plan).IsValid, Is.True, $"{objective} {options.RoundCount}x{options.RoundDuration}");
        }
    }

    [Test]
    public void RestOverride_SetsRestBetweenMainRoundsAndKeepsTheLastAndTheRest()
    {
        var plan = new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(Options(rounds: 3), 5));

        var changed = PureWorkoutRestOverride.Apply(plan, TimeSpan.FromSeconds(30));

        Assert.That(changed.Rounds.Take(2).Select(r => r.RestAfter), Is.All.EqualTo(TimeSpan.FromSeconds(30)));
        Assert.That(changed.Rounds[^1].RestAfter, Is.EqualTo(plan.Rounds[^1].RestAfter));
        Assert.That(changed.Rounds.Select(r => r.Duration), Is.EqualTo(plan.Rounds.Select(r => r.Duration)));
        Assert.That(changed.WarmUp, Is.EqualTo(plan.WarmUp));
        Assert.That(changed.CoolDown, Is.EqualTo(plan.CoolDown));
        Assert.That(changed.Id, Is.EqualTo(plan.Id));
    }

    [Test]
    public void Compose_AppliesTheControlsOnTopOfTheDefaultsAndClamps()
    {
        var defaults = Options();

        var options = PureCustomWorkoutRequest.Compose(defaults, objectiveIndex: 99, shadowboxing: false, rounds: 20, roundMinutes: 2.4, restSeconds: 50,
            includeKicks: false, includeKnees: true, includeElbows: false, includeDefense: true);

        Assert.That(options.Objective, Is.EqualTo(PureCustomWorkoutRequest.Objectives[^1]));
        Assert.That(options.TrainingMode, Is.EqualTo(TrainingMode.HeavyBag));
        Assert.That(options.RoundCount, Is.EqualTo(PureCustomWorkoutRequest.MaxRounds));
        Assert.That(options.RoundDuration, Is.EqualTo(TimeSpan.FromMinutes(2)));
        Assert.That(options.Rest, Is.EqualTo(TimeSpan.FromSeconds(45)));
        Assert.That(options.Restrictions, Is.EqualTo(new[] { RestrictableCategory.Kicks, RestrictableCategory.Elbows }));
        Assert.That(options.Sport, Is.EqualTo(defaults.Sport));
    }

    [Test]
    public void Compose_WithEveryTechniqueIncluded_CreatesNoRestrictions()
    {
        var options = PureCustomWorkoutRequest.Compose(Options(), objectiveIndex: 0, shadowboxing: false, rounds: 4, roundMinutes: 3, restSeconds: 60,
            includeKicks: true, includeKnees: true, includeElbows: true, includeDefense: true);

        Assert.That(options.Restrictions, Is.Empty);
    }

    [TestCase(false, true, true, true, RestrictableCategory.Kicks)]
    [TestCase(true, false, true, true, RestrictableCategory.Knees)]
    [TestCase(true, true, false, true, RestrictableCategory.Elbows)]
    [TestCase(true, true, true, false, RestrictableCategory.Defense)]
    public void Compose_ExcludingOneTechnique_RestrictsOnlyThatFamily(
        bool includeKicks,
        bool includeKnees,
        bool includeElbows,
        bool includeDefense,
        RestrictableCategory restriction)
    {
        var options = PureCustomWorkoutRequest.Compose(Options(), objectiveIndex: 0, shadowboxing: false, rounds: 4, roundMinutes: 3, restSeconds: 60,
            includeKicks, includeKnees, includeElbows, includeDefense);

        Assert.That(options.Restrictions, Is.EqualTo(new[] { restriction }));
    }
}
