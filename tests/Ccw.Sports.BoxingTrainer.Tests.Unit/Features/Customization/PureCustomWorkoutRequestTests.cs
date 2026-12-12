using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Customization;

/// <summary>The customization conversion must clamp unreasonable choices, honour restrictions and rest, and always produce a plannable request.</summary>
[TestFixture]
public sealed class PureCustomWorkoutRequestTests
{
    private static CustomWorkoutOptions Options(
        int rounds = 4, double roundMinutes = 3, int restSeconds = 60, WorkoutObjective objective = WorkoutObjective.AerobicConditioning, params RestrictableCategory[] restrictions) =>
        new(CombatSport.Kickboxing, TrainingMode.Shadowboxing, objective, SkillLevel.Intermediate, 5, rounds, TimeSpan.FromMinutes(roundMinutes), TimeSpan.FromSeconds(restSeconds), [.. restrictions], []);

    [Test]
    public void FocusDefaultsAndComboLimitsComeFromTheSharedCatalog()
    {
        Assert.That(WorkoutFocusCatalog.Definitions.Select(definition => definition.Objective), Is.EqualTo(WorkoutFocusCatalog.All));

        foreach (var focus in WorkoutFocusCatalog.Definitions)
        {
            var options = PureCustomWorkoutRequest.ForFocus(Options(), focus.Objective);
            Assert.That((options.RoundCount, options.RoundDuration, options.Rest, options.Intensity),
                Is.EqualTo((focus.DefaultRoundCount, focus.DefaultRoundDuration, focus.DefaultRest, focus.DefaultIntensity)), focus.Objective.ToString());
            Assert.That(RestSchedulePolicy.RestAfterRound(focus.Objective, focus.DefaultIntensity, SkillLevel.Intermediate),
                Is.GreaterThanOrEqualTo(focus.DefaultRest), focus.Objective.ToString());
        }
    }

    [Test]
    public void Clamp_PullsEveryNumberIntoTheOfferedRanges()
    {
        var clamped = PureCustomWorkoutRequest.Clamp(Options(rounds: 99, roundMinutes: 40, restSeconds: 7) with { Intensity = 99 });

        Assert.That(clamped.RoundCount, Is.EqualTo(PureCustomWorkoutRequest.MaxRounds));
        Assert.That(clamped.RoundDuration, Is.EqualTo(TimeSpan.FromSeconds(PureCustomWorkoutRequest.MaxRoundSeconds)));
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

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    public void TotalMinutes_LeavesOutTheBlocksSwitchedOff(bool warmUp, bool coolDown)
    {
        var options = PureCustomWorkoutRequest.Clamp(Options(4, 3, 60)) with { IncludeWarmUp = warmUp, IncludeCoolDown = coolDown };
        var planned = PureWorkoutRestOverride.Apply(new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(options, 4)), options.Rest);
        var started = PureOptionalBlocks.Apply(planned, warmUp, coolDown);

        Assert.That(PureCustomWorkoutRequest.TotalMinutes(options), Is.EqualTo((int)Math.Round(started.TotalDuration.TotalMinutes, MidpointRounding.AwayFromZero)));
        Assert.That(PureCustomWorkoutRequest.TotalDuration(options), Is.EqualTo(planned.TotalDuration), "the length limit still counts the whole plan");
    }

    [TestCase(3, 2.5, 45)]
    [TestCase(2, 10.0, 15)]
    [TestCase(1, 0.5, 15)]
    public void TotalMinutes_MatchesTheLengthOfThePlannedWorkout_ForFineGrainedAndLongRounds(int rounds, double roundMinutes, int restSeconds)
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
    [TestCase(WorkoutObjective.Technique)]
    [TestCase(WorkoutObjective.SpeedAndPower)]
    [TestCase(WorkoutObjective.SpeedAndPower)]
    [TestCase(WorkoutObjective.AerobicConditioning)]
    [TestCase(WorkoutObjective.HighIntensityIntervalTraining)]
    [TestCase(WorkoutObjective.Technique)]
    [TestCase(WorkoutObjective.AerobicConditioning)]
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

        var options = PureCustomWorkoutRequest.Compose(defaults, objectiveIndex: 99, shadowboxing: false, rounds: 20, roundSeconds: 154, restSeconds: 52,
            includeKicks: false, includeKnees: true, includeElbows: false, includeDefense: true);

        Assert.That(options.Objective, Is.EqualTo(PureCustomWorkoutRequest.Objectives[^1]));
        Assert.That(options.TrainingMode, Is.EqualTo(TrainingMode.HeavyBag));
        Assert.That(options.RoundCount, Is.EqualTo(PureCustomWorkoutRequest.MaxRounds));
        Assert.That(options.RoundDuration, Is.EqualTo(TimeSpan.FromSeconds(150)));
        Assert.That(options.Rest, Is.EqualTo(TimeSpan.FromSeconds(50)));
        Assert.That(options.Restrictions, Is.EqualTo(new[] { RestrictableCategory.Kicks, RestrictableCategory.Elbows }));
        Assert.That(options.Sport, Is.EqualTo(CombatSport.Kickboxing), "knees stay selected, so the workout counts as the narrowest sport allowing them");
    }

    [Test]
    public void Compose_WithEveryTechniqueIncluded_CreatesNoRestrictions()
    {
        var options = PureCustomWorkoutRequest.Compose(Options(), objectiveIndex: 0, shadowboxing: false, rounds: 4, roundSeconds: 180, restSeconds: 60,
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
        var options = PureCustomWorkoutRequest.Compose(Options(), objectiveIndex: 0, shadowboxing: false, rounds: 4, roundSeconds: 180, restSeconds: 60,
            includeKicks, includeKnees, includeElbows, includeDefense);

        Assert.That(options.Restrictions, Is.EqualTo(new[] { restriction }));
    }

    [TestCase(154.0, 150)]
    [TestCase(155.0, 160)]
    [TestCase(0.0, 30)]
    [TestCase(9999.0, 600)]
    [TestCase(double.NaN, 30)]
    public void Snap_RoundLength_LandsOnTheTenSecondGrid(double raw, int expected) =>
        Assert.That(PureCustomWorkoutRequest.Snap(raw, PureCustomWorkoutRequest.MinRoundSeconds, PureCustomWorkoutRequest.MaxRoundSeconds, PureCustomWorkoutRequest.RoundStepSeconds), Is.EqualTo(expected));

    [TestCase(52.0, 50)]
    [TestCase(53.0, 55)]
    [TestCase(1.0, 15)]
    [TestCase(500.0, 120)]
    public void Snap_Rest_LandsOnTheFiveSecondGrid(double raw, int expected) =>
        Assert.That(PureCustomWorkoutRequest.Snap(raw, PureCustomWorkoutRequest.MinRestSeconds, PureCustomWorkoutRequest.MaxRestSeconds, PureCustomWorkoutRequest.RestStepSeconds), Is.EqualTo(expected));

    [TestCase(4.4, 4)]
    [TestCase(4.6, 5)]
    [TestCase(20.0, 12)]
    public void Snap_Rounds_AreWholeNumbers(double raw, int expected) =>
        Assert.That(PureCustomWorkoutRequest.Snap(raw, PureCustomWorkoutRequest.MinRounds, PureCustomWorkoutRequest.MaxRounds, PureCustomWorkoutRequest.RoundCountStep), Is.EqualTo(expected));

    [Test]
    public void Snap_WithANonPositiveStep_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => PureCustomWorkoutRequest.Snap(1, 0, 10, 0));

    [Test]
    public void Snap_WithAMinimumAboveTheMaximum_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => PureCustomWorkoutRequest.Snap(1, 10, 0, 1));

    [Test]
    public void TwelveTenMinuteRounds_ExceedThePlannerLimit_AndTheLargestFittingValuesFit()
    {
        var options = Options(rounds: 12, roundMinutes: 10, restSeconds: 60);

        Assert.That(PureCustomWorkoutRequest.FitsWorkoutLimit(options), Is.False);
        Assert.That(Assert.Throws<Ccw.Sports.BoxingTrainer.Domain.Workouts.DomainValidationException>(() =>
            new Ccw.Sports.BoxingTrainer.Domain.Planning.WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(options, 4))), Is.Not.Null);

        var rounds = PureCustomWorkoutRequest.LargestFittingRounds(options);
        var seconds = PureCustomWorkoutRequest.LargestFittingRoundSeconds(options);

        Assert.That(rounds, Is.LessThan(12));
        Assert.That(PureCustomWorkoutRequest.FitsWorkoutLimit(options with { RoundCount = rounds }), Is.True);
        Assert.That(PureCustomWorkoutRequest.FitsWorkoutLimit(options with { RoundCount = rounds + 1 }), Is.False, "the largest fitting number of rounds is exact");
        Assert.That(seconds, Is.LessThan(600));
        Assert.That(PureCustomWorkoutRequest.FitsWorkoutLimit(options with { RoundDuration = TimeSpan.FromSeconds(seconds) }), Is.True);
        Assert.That(PureCustomWorkoutRequest.FitsWorkoutLimit(options with { RoundDuration = TimeSpan.FromSeconds(seconds + 10) }), Is.False);
    }

    [Test]
    public void TheLargestFittingValues_OfAWorkoutThatAlreadyFits_AreUnchanged()
    {
        var options = Options(rounds: 4, roundMinutes: 3, restSeconds: 60);

        Assert.That(PureCustomWorkoutRequest.LargestFittingRounds(options), Is.EqualTo(4));
        Assert.That(PureCustomWorkoutRequest.LargestFittingRoundSeconds(options), Is.EqualTo(180));
        Assert.That(PureCustomWorkoutRequest.LargestFittingRestSeconds(options), Is.EqualTo(60));
    }

    [Test]
    public void TotalDuration_IsWhatThePlannerPlans()
    {
        var options = PureCustomWorkoutRequest.Clamp(Options(rounds: 9, roundMinutes: 5, restSeconds: 30));
        var planned = PureWorkoutRestOverride.Apply(new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(options, 4)), options.Rest);

        Assert.That(PureCustomWorkoutRequest.TotalDuration(options), Is.EqualTo(planned.TotalDuration));
    }
}
