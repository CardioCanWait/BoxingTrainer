using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.Recommendations;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Recommendations;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Recommendations.RecommendationFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Recommendations;

[TestFixture]
public sealed class PureWorkoutRecommenderTests
{
    // ---- new users ----

    [Test]
    public void Recommend_NoHistory_OffersTheStarterWorkout()
    {
        var result = PureWorkoutRecommender.Recommend(Input());

        Assert.That(result.Source, Is.EqualTo(RecommendationSource.Starter));
        Assert.That(result.Reason, Is.EqualTo(RecommendationReason.FirstSession));
        Assert.That(result.Plan, Is.Not.Null);
        Assert.That(result.Spec.SkillLevel, Is.EqualTo(SkillLevel.Beginner));
        Assert.That(result.Spec.Objective, Is.EqualTo(WorkoutObjective.Technique));
    }

    [Test]
    public void Recommend_StarterFollowsPreferencesAndExclusions()
    {
        var preferences = new UserPreferences([CombatSport.Kickboxing], TrainingMode.Shadowboxing, excludedTechniqueIds: ["jab"]);

        var result = PureWorkoutRecommender.Recommend(Input(preferences: preferences));

        Assert.That(result.Plan!.Sport, Is.EqualTo(CombatSport.Kickboxing));
        Assert.That(result.Plan.TrainingMode, Is.EqualTo(TrainingMode.Shadowboxing));
        Assert.That(result.Plan.Rounds.SelectMany(r => r.Drills).SelectMany(d => d.Techniques).Select(t => t.TechniqueId), Does.Not.Contain("jab"));
        Assert.That(result.Spec.ExcludedTechniqueIds, Is.EqualTo(new[] { "jab" }));
    }

    [Test]
    public void Recommend_OnlyAbandonedSessions_StillOffersTheStarter() =>
        Assert.That(
            PureWorkoutRecommender.Recommend(Input(history: [Entry("a", 1, WorkoutObjective.Power, WorkoutCompletionStatus.EndedEarly)])).Source,
            Is.EqualTo(RecommendationSource.Starter));

    [Test]
    public void Recommend_StarterImpossibleBecauseOfExclusions_AsksForGeneration()
    {
        var preferences = new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag, excludedTechniqueIds:
            ["jab", "cross", "lead-hook", "rear-hook", "lead-uppercut", "rear-uppercut", "body-jab", "body-cross", "lead-body-hook", "rear-body-hook"]);

        var result = PureWorkoutRecommender.Recommend(Input(preferences: preferences));

        Assert.That(result.Source, Is.EqualTo(RecommendationSource.NeedsGeneration));
        Assert.That(result.Plan, Is.Null);
    }

    // ---- balance and variety ----

    [Test]
    public void Recommend_NeverRepeatsTheObjectiveOfTheLatestSession()
    {
        foreach (var objective in PureWorkoutRecommender.ObjectivesFor(SkillLevel.Advanced))
        {
            var result = PureWorkoutRecommender.Recommend(Input(Advanced, [Entry("a", 1, objective)]));

            Assert.That(result.Spec.Objective, Is.Not.EqualTo(objective));
        }
    }

    [Test]
    public void Recommend_UnfinishedLatestSession_ObjectiveIsAlsoSkipped()
    {
        var result = PureWorkoutRecommender.Recommend(Input(Beginner,
            [Entry("a", 1, WorkoutObjective.Technique), Entry("b", 2, WorkoutObjective.AerobicConditioning, WorkoutCompletionStatus.EndedEarly)]));

        Assert.That(result.Spec.Objective, Is.Not.EqualTo(WorkoutObjective.AerobicConditioning));
    }

    [Test]
    public void Recommend_PrefersAnObjectiveNeverCompleted()
    {
        var history = new[]
        {
            Entry("a", 1, WorkoutObjective.Technique),
            Entry("b", 2, WorkoutObjective.AerobicConditioning),
            Entry("c", 3, WorkoutObjective.Coordination),
            Entry("d", 4, WorkoutObjective.Technique),
        };

        var result = PureWorkoutRecommender.Recommend(Input(Beginner, history));

        Assert.That(result.Spec.Objective, Is.EqualTo(WorkoutObjective.MixedConditioning));
        Assert.That(result.Reason, Is.EqualTo(RecommendationReason.NotTrainedYet));
    }

    [Test]
    public void Recommend_AllSuitableObjectivesTrained_PicksTheOneTrainedLongestAgo()
    {
        var history = new[]
        {
            Entry("a", 1, WorkoutObjective.AerobicConditioning),
            Entry("b", 5, WorkoutObjective.Coordination),
            Entry("c", 9, WorkoutObjective.MixedConditioning),
            Entry("d", 12, WorkoutObjective.Technique),
        };

        var result = PureWorkoutRecommender.Recommend(Input(Beginner, history));

        Assert.That(result.Spec.Objective, Is.EqualTo(WorkoutObjective.AerobicConditioning));
        Assert.That(result.Reason, Is.EqualTo(RecommendationReason.LongestSinceTrained));
    }

    [Test]
    public void Recommend_AnEndedEarlySessionDoesNotCountAsTrainingTheObjective()
    {
        var history = new[]
        {
            Entry("a", 1, WorkoutObjective.AerobicConditioning, WorkoutCompletionStatus.EndedEarly),
            Entry("b", 2, WorkoutObjective.Technique),
        };

        var result = PureWorkoutRecommender.Recommend(Input(Beginner, history));

        Assert.That(result.Spec.Objective, Is.EqualTo(WorkoutObjective.AerobicConditioning));
        Assert.That(result.Reason, Is.EqualTo(RecommendationReason.NotTrainedYet));
    }

    [TestCase(SkillLevel.Beginner, 4)]
    [TestCase(SkillLevel.Intermediate, 7)]
    [TestCase(SkillLevel.Advanced, 8)]
    public void Recommend_FollowingTheRecommendationRepeatedly_CoversEverySuitableObjectiveWithoutImmediateRepeats(SkillLevel skill, int expectedObjectives)
    {
        var profile = skill switch { SkillLevel.Beginner => Beginner, SkillLevel.Intermediate => Intermediate, _ => Advanced };
        var history = new List<WorkoutHistoryEntry> { Entry("start", 0, WorkoutObjective.Technique) };
        var chosen = new List<WorkoutObjective>();

        for (var i = 1; i <= expectedObjectives * 2; i++)
        {
            var objective = PureWorkoutRecommender.Recommend(Input(profile, history)).Spec.Objective;
            chosen.Add(objective);
            history.Add(Entry($"h{i}", i, objective));
        }

        Assert.That(PureWorkoutRecommender.ObjectivesFor(skill), Has.Count.EqualTo(expectedObjectives));
        Assert.That(chosen.Take(expectedObjectives).Distinct().Count(), Is.GreaterThanOrEqualTo(expectedObjectives - 1), "a full rotation covers all but the starting objective");
        Assert.That(chosen.Distinct().Count(), Is.EqualTo(expectedObjectives));
        for (var i = 1; i < chosen.Count; i++)
        {
            Assert.That(chosen[i], Is.Not.EqualTo(chosen[i - 1]));
        }

        foreach (var objective in chosen)
        {
            Assert.That(PureWorkoutRecommender.ObjectivesFor(skill), Does.Contain(objective));
        }
    }

    [Test]
    public void ObjectivesFor_BeginnersGetNoDemandingObjectives()
    {
        var beginner = PureWorkoutRecommender.ObjectivesFor(SkillLevel.Beginner);

        Assert.That(beginner, Does.Not.Contain(WorkoutObjective.Power));
        Assert.That(beginner, Does.Not.Contain(WorkoutObjective.HighIntensityConditioning));
        Assert.That(beginner, Does.Not.Contain(WorkoutObjective.FightOriented));
    }

    [Test]
    public void Recommend_IsIndependentOfHistoryOrderAndDeterministic()
    {
        var history = new[]
        {
            Entry("a", 1, WorkoutObjective.Technique),
            Entry("b", 2, WorkoutObjective.Power),
            Entry("c", 3, WorkoutObjective.Coordination),
            Entry("d", 4, WorkoutObjective.AerobicConditioning),
        };

        var forward = PureWorkoutRecommender.Recommend(Input(Advanced, history));
        var backward = PureWorkoutRecommender.Recommend(Input(Advanced, history.Reverse()));

        Assert.That(backward, Is.EqualTo(forward));
        Assert.That(PureWorkoutRecommender.Recommend(Input(Advanced, history)), Is.EqualTo(forward));
    }

    // ---- specification ----

    [TestCase(2.9, SkillLevel.Beginner)]
    [TestCase(3.99, SkillLevel.Beginner)]
    [TestCase(4.0, SkillLevel.Intermediate)]
    [TestCase(6.99, SkillLevel.Intermediate)]
    [TestCase(7.0, SkillLevel.Advanced)]
    public void EstimateSkill_FollowsComplexity(double complexity, SkillLevel expected) =>
        Assert.That(PureWorkoutRecommender.EstimateSkill(new AdaptationProfile(5, 100, complexity)), Is.EqualTo(expected));

    [Test]
    public void Recommend_SpecTakesDialsFromTheProfileAndModeFromPreferences()
    {
        var profile = new AdaptationProfile(6.4, 112.4, 7.6);
        var preferences = new UserPreferences([CombatSport.MuayThai], TrainingMode.Shadowboxing, excludedTechniqueIds: ["lead-elbow"]);

        var spec = PureWorkoutRecommender.Recommend(Input(profile, [Entry("a", 1, WorkoutObjective.Technique)], preferences: preferences)).Spec;

        Assert.That(spec.Sport, Is.EqualTo(CombatSport.MuayThai));
        Assert.That(spec.RulesetId, Is.EqualTo("standard"));
        Assert.That(spec.TrainingMode, Is.EqualTo(TrainingMode.Shadowboxing));
        Assert.That(spec.SkillLevel, Is.EqualTo(SkillLevel.Advanced));
        Assert.That(spec.Complexity, Is.EqualTo(8));
        Assert.That(spec.PacePercent, Is.EqualTo(112));
        Assert.That(spec.ExcludedTechniqueIds, Is.EqualTo(new[] { "lead-elbow" }));
    }

    [Test]
    public void Recommend_IntensityIsNudgedByObjectiveAndStaysOnTheScale()
    {
        var profile = new AdaptationProfile(10, 100, 8);

        var spec = PureWorkoutRecommender.Recommend(Input(profile, [Entry("a", 1, WorkoutObjective.Technique), Entry("b", 2, WorkoutObjective.AerobicConditioning), Entry("c", 3, WorkoutObjective.Coordination), Entry("d", 4, WorkoutObjective.MixedConditioning), Entry("e", 5, WorkoutObjective.FightOriented), Entry("f", 6, WorkoutObjective.SpeedAndExplosiveness), Entry("g", 7, WorkoutObjective.HighIntensityConditioning)])).Spec;

        Assert.That(spec.Objective, Is.EqualTo(WorkoutObjective.Power));
        Assert.That(spec.Intensity, Is.EqualTo(10));
    }

    [Test]
    public void Recommend_SessionLengthGrowsWithSkill()
    {
        var entry = new[] { Entry("a", 1, WorkoutObjective.Technique) };

        var beginner = PureWorkoutRecommender.Recommend(Input(Beginner, entry)).Spec;
        var advanced = PureWorkoutRecommender.Recommend(Input(Advanced, entry)).Spec;

        Assert.That(advanced.RoundCount * advanced.RoundDuration, Is.GreaterThan(beginner.RoundCount * beginner.RoundDuration));
    }

    // ---- curated selection ----

    [Test]
    public void Recommend_NoMatchingCuratedWorkout_AsksForGeneration()
    {
        var curated = new[] { Curated("kick", WorkoutObjective.Power, CombatSport.Kickboxing), Curated("other", WorkoutObjective.Technique, mode: TrainingMode.Shadowboxing) };

        var result = PureWorkoutRecommender.Recommend(Input(Beginner, [Entry("a", 1, WorkoutObjective.Technique)], curated));

        Assert.That(result.Source, Is.EqualTo(RecommendationSource.NeedsGeneration));
        Assert.That(result.Plan, Is.Null);
    }

    [Test]
    public void Recommend_MatchingCuratedWorkout_IsUsedAsPublished()
    {
        var match = Curated("aerobic-bag", WorkoutObjective.AerobicConditioning);

        var result = PureWorkoutRecommender.Recommend(Input(Beginner, [Entry("a", 1, WorkoutObjective.Technique)], [match, Curated("wrong-objective", WorkoutObjective.Coordination)]));

        Assert.That(result.Source, Is.EqualTo(RecommendationSource.Curated));
        Assert.That(result.Plan, Is.EqualTo(match.Plan));
    }

    [Test]
    public void Recommend_CuratedWorkoutAboveTheUsersLevel_IsIgnored()
    {
        var tooHard = Curated("aerobic-adv", WorkoutObjective.AerobicConditioning, skill: SkillLevel.Advanced);

        var result = PureWorkoutRecommender.Recommend(Input(Beginner, [Entry("a", 1, WorkoutObjective.Technique)], [tooHard]));

        Assert.That(result.Source, Is.EqualTo(RecommendationSource.NeedsGeneration));
    }

    [Test]
    public void Recommend_CuratedWorkoutWithAnExcludedTechnique_IsIgnored()
    {
        var preferences = new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag, excludedTechniqueIds: ["cross"]);

        var result = PureWorkoutRecommender.Recommend(Input(Beginner, [Entry("a", 1, WorkoutObjective.Technique)], [Curated("aerobic", WorkoutObjective.AerobicConditioning)], preferences));

        Assert.That(result.Source, Is.EqualTo(RecommendationSource.NeedsGeneration));
    }

    [Test]
    public void Recommend_CuratedWorkoutWithExcludedWarmUpTechnique_IsIgnored()
    {
        var preferences = new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag, excludedTechniqueIds: ["cross"]);
        var matching = Curated("aerobic", WorkoutObjective.AerobicConditioning);
        var plan = matching.Plan;
        var jabOnlyRound = WorkoutPlanFixtures.Round("r1", drills: new DrillPlan(
            "jab-only", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Jab()], TimeSpan.FromSeconds(20), TimeSpan.FromMilliseconds(450),
            performTime: TimeSpan.FromSeconds(4)));
        var warmUp = WorkoutPlanFixtures.Round("warm-up", drills: WorkoutPlanFixtures.CalledDrill("warm-up-call"));
        var curatedWithWarmUp = new CuratedWorkout(new WorkoutPlan(
            plan.Id, plan.Sport, plan.RulesetId, plan.Objective, plan.SkillLevel, plan.TrainingMode, plan.Intensity,
            [jabOnlyRound], warmUp), matching.Version);

        var result = PureWorkoutRecommender.Recommend(Input(
            Beginner,
            [Entry("a", 1, WorkoutObjective.Technique)],
            [curatedWithWarmUp],
            preferences));

        Assert.That(result.Source, Is.EqualTo(RecommendationSource.NeedsGeneration));
    }

    [Test]
    public void Recommend_CuratedWorkoutWithExcludedCoolDownTechnique_IsIgnored()
    {
        var preferences = new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag, excludedTechniqueIds: ["cross"]);
        var matching = Curated("aerobic", WorkoutObjective.AerobicConditioning);
        var plan = matching.Plan;
        var jabOnlyRound = WorkoutPlanFixtures.Round("r1", drills: new DrillPlan(
            "jab-only", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Jab()], TimeSpan.FromSeconds(20), TimeSpan.FromMilliseconds(450),
            performTime: TimeSpan.FromSeconds(4)));
        var coolDown = WorkoutPlanFixtures.Round("cool-down", drills: WorkoutPlanFixtures.CalledDrill("cool-down-call"));
        var curatedWithCoolDown = new CuratedWorkout(new WorkoutPlan(
            plan.Id, plan.Sport, plan.RulesetId, plan.Objective, plan.SkillLevel, plan.TrainingMode, plan.Intensity,
            [jabOnlyRound], coolDown: coolDown), matching.Version);

        var result = PureWorkoutRecommender.Recommend(Input(
            Beginner,
            [Entry("a", 1, WorkoutObjective.Technique)],
            [curatedWithCoolDown],
            preferences));

        Assert.That(result.Source, Is.EqualTo(RecommendationSource.NeedsGeneration));
    }

    [Test]
    public void Recommend_SeveralCuratedMatches_PicksTheOneDoneLeastRecentlyThenByIdForVariety()
    {
        var first = Curated("aerobic-a", WorkoutObjective.AerobicConditioning);
        var second = Curated("aerobic-b", WorkoutObjective.AerobicConditioning);
        var history = new[]
        {
            Entry("x", 1, WorkoutObjective.AerobicConditioning, planId: "aerobic-a"),
            Entry("c", 2, WorkoutObjective.Coordination),
            Entry("m", 3, WorkoutObjective.MixedConditioning),
            Entry("y", 4, WorkoutObjective.Technique),
        };

        var result = PureWorkoutRecommender.Recommend(Input(Beginner, history, [first, second]));

        Assert.That(result.Plan!.Id, Is.EqualTo("aerobic-b"));
        Assert.That(PureWorkoutRecommender.Recommend(Input(Beginner, [Entry("y", 2, WorkoutObjective.Technique)], [second, first])).Plan!.Id, Is.EqualTo("aerobic-a"));
    }

    [Test]
    public void Recommend_CuratedWorkoutWithATechniqueIllegalUnderTheSpecRuleset_IsIgnored()
    {
        var elbow = new TechniqueCall("lead-elbow", TechniqueCategory.Elbow, StanceLimb.LeadHand, TargetLevel.High);
        var drill = new DrillPlan("d", WorkoutObjective.AerobicConditioning, DrillExecutionMode.IndividualCommands, [elbow], TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(2));
        var round = new RoundPlan("r", WorkoutObjective.AerobicConditioning, TimeSpan.FromMinutes(2), [drill], 3, TimeSpan.Zero);
        var plan = new WorkoutPlan("k1-elbows", CombatSport.Kickboxing, "full-contact", WorkoutObjective.AerobicConditioning, SkillLevel.Beginner, TrainingMode.HeavyBag, 4, [round]);
        var preferences = new UserPreferences([CombatSport.Kickboxing], TrainingMode.HeavyBag);

        var result = PureWorkoutRecommender.Recommend(Input(Beginner, [Entry("a", 1, WorkoutObjective.Technique)], [new CuratedWorkout(plan, 1)], preferences));

        Assert.That(result.Source, Is.EqualTo(RecommendationSource.NeedsGeneration));
    }

    [Test]
    public void Recommend_CuratedWorkoutsOfSeveralLevels_PrefersTheOneClosestToTheUsersLevel()
    {
        var easy = Curated("aerobic-01-beginner", WorkoutObjective.AerobicConditioning);
        var fitting = Curated("aerobic-02-intermediate", WorkoutObjective.AerobicConditioning, skill: SkillLevel.Intermediate);

        var result = PureWorkoutRecommender.Recommend(Input(Intermediate, [Entry("a", 1, WorkoutObjective.Technique)], [easy, fitting]));

        Assert.That(result.Plan!.Id, Is.EqualTo("aerobic-02-intermediate"));
    }

    [Test]
    public void Recommend_NullInput_Throws() =>
        Assert.Throws<ArgumentNullException>(() => PureWorkoutRecommender.Recommend(null!));
}
