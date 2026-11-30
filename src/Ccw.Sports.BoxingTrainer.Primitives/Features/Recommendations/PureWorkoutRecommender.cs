using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.Recommendations;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Sports;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Recommendations;

/// <summary>
/// Chooses the "Recommended for You" workout from the user's history, preferences and adaptation profile. Deterministic and clock-free:
/// <list type="number">
/// <item>No completed session yet: the built-in starter workout (<see cref="PureStarterWorkout"/>).</item>
/// <item>Otherwise the skill level is estimated from the adapted complexity and the objectives suitable for that level are ranked for balanced development:
/// never completed first, then the one completed longest ago (an ended-early session does not count as training the objective), then the one trained least often,
/// then a fixed rotation order. The objective of the most recent session (even an unfinished one) is skipped unless it is the only suitable one, so two
/// recommendations in a row differ.</item>
/// <item>The specification takes the first chosen sport and the mode from the preferences and intensity, complexity and pace from the profile (intensity nudged by the objective).</item>
/// <item>A curated workout that matches the specification (sport, mode, objective, level not above the estimate, none of the excluded techniques) is preferred,
/// the one closest to the user's level first, then the one done least recently; otherwise the specification is returned for a generator to realise.</item>
/// </list>
/// </summary>
public static class PureWorkoutRecommender
{
    private static readonly WorkoutObjective[] RotationOrder =
    [
        WorkoutObjective.Technique,
        WorkoutObjective.AerobicConditioning,
        WorkoutObjective.Coordination,
        WorkoutObjective.SpeedAndExplosiveness,
        WorkoutObjective.Power,
        WorkoutObjective.MixedConditioning,
        WorkoutObjective.HighIntensityConditioning,
        WorkoutObjective.FightOriented,
    ];

    /// <summary>Builds the recommendation for <paramref name="input"/>.</summary>
    public static WorkoutRecommendation Recommend(RecommendationInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var preferences = input.Preferences;
        var completed = input.History.Where(h => h.Status == WorkoutCompletionStatus.Completed).ToList();

        if (completed.Count == 0)
        {
            return Starter(input);
        }

        var skill = EstimateSkill(input.Profile);
        var objective = ChooseObjective(input.History, completed, skill, out var reason);
        var spec = CreateSpec(preferences, input.Profile, skill, objective);
        var curated = PickCurated(input, spec);
        return curated is null
            ? new WorkoutRecommendation(RecommendationSource.NeedsGeneration, reason, spec, null)
            : new WorkoutRecommendation(RecommendationSource.Curated, reason, spec, curated.Plan);
    }

    /// <summary>Skill level implied by the adapted complexity: below 4 beginner, below 7 intermediate, otherwise advanced.</summary>
    public static SkillLevel EstimateSkill(AdaptationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return profile.Complexity < 4 ? SkillLevel.Beginner : profile.Complexity < 7 ? SkillLevel.Intermediate : SkillLevel.Advanced;
    }

    /// <summary>The objectives suitable for a level, in rotation order: beginners get technique, aerobic, coordination and mixed work; intermediates add speed, power and interval conditioning; advanced adds fight-oriented rounds.</summary>
    public static IReadOnlyList<WorkoutObjective> ObjectivesFor(SkillLevel skill) =>
        RotationOrder.Where(o => IsSuitable(o, skill)).ToList();

    private static bool IsSuitable(WorkoutObjective objective, SkillLevel skill) => objective switch
    {
        WorkoutObjective.Technique or WorkoutObjective.AerobicConditioning or WorkoutObjective.Coordination or WorkoutObjective.MixedConditioning => true,
        WorkoutObjective.SpeedAndExplosiveness or WorkoutObjective.Power or WorkoutObjective.HighIntensityConditioning => skill >= SkillLevel.Intermediate,
        WorkoutObjective.FightOriented => skill == SkillLevel.Advanced,
        _ => false,
    };

    // The home screen offers the recommendation first, so it takes the first turn among the chosen sports.
    private static CombatSport RecommendedSport(UserPreferences preferences) => PureSportSelection.Turn(preferences.Sports, 0);

    private static WorkoutRecommendation Starter(RecommendationInput input)
    {
        var preferences = input.Preferences;
        var plan = PureStarterWorkout.Create(RecommendedSport(preferences), preferences.TrainingMode, preferences.ExcludedTechniqueIds);
        var spec = CreateSpec(preferences, AdaptationProfile.Starter, SkillLevel.Beginner, WorkoutObjective.Technique);
        return plan is null
            ? new WorkoutRecommendation(RecommendationSource.NeedsGeneration, RecommendationReason.FirstSession, spec, null)
            : new WorkoutRecommendation(RecommendationSource.Starter, RecommendationReason.FirstSession, spec, plan);
    }

    private static WorkoutObjective ChooseObjective(
        IReadOnlyList<WorkoutHistoryEntry> history,
        List<WorkoutHistoryEntry> completed,
        SkillLevel skill,
        out RecommendationReason reason)
    {
        var suitable = ObjectivesFor(skill);
        var latest = history.OrderByDescending(h => h.CompletedAt).ThenBy(h => h.Id, StringComparer.Ordinal).First();
        var candidates = suitable.Count > 1 ? suitable.Where(o => o != latest.Objective).ToList() : suitable.ToList();

        // Candidates are already in RotationOrder and OrderBy is stable, so rotation order is the final tie-break.
        var chosen = candidates
            .OrderBy(o => completed.Any(h => h.Objective == o) ? 1 : 0)
            .ThenBy(o => completed.Where(h => h.Objective == o).Select(h => h.CompletedAt).DefaultIfEmpty(DateTimeOffset.MinValue).Max())
            .ThenBy(o => completed.Count(h => h.Objective == o))
            .First();

        reason = completed.Any(h => h.Objective == chosen) ? RecommendationReason.LongestSinceTrained : RecommendationReason.NotTrainedYet;
        return chosen;
    }

    private static WorkoutRecommendationSpec CreateSpec(UserPreferences preferences, AdaptationProfile profile, SkillLevel skill, WorkoutObjective objective)
    {
        var (rounds, roundLength, rest) = skill switch
        {
            SkillLevel.Beginner => (3, TimeSpan.FromMinutes(2), TimeSpan.FromSeconds(60)),
            SkillLevel.Intermediate => (5, TimeSpan.FromMinutes(3), TimeSpan.FromSeconds(60)),
            _ => (6, TimeSpan.FromMinutes(3), TimeSpan.FromSeconds(45)),
        };

        return new WorkoutRecommendationSpec(
            RecommendedSport(preferences),
            SportRuleset.DefaultFor(RecommendedSport(preferences)).Id,
            objective,
            skill,
            preferences.TrainingMode,
            intensity: ClampLevel(profile.Intensity + IntensityOffset(objective)),
            complexity: ClampLevel(profile.Complexity),
            pacePercent: (int)Math.Round(profile.PacePercent, MidpointRounding.AwayFromZero),
            rounds,
            roundLength,
            rest,
            preferences.ExcludedTechniqueIds);
    }

    private static double IntensityOffset(WorkoutObjective objective) => objective switch
    {
        WorkoutObjective.Technique or WorkoutObjective.Coordination or WorkoutObjective.AerobicConditioning => -1,
        WorkoutObjective.Power or WorkoutObjective.HighIntensityConditioning or WorkoutObjective.SpeedAndExplosiveness => 1,
        _ => 0,
    };

    private static int ClampLevel(double value) =>
        (int)Math.Clamp(Math.Round(value, MidpointRounding.AwayFromZero), RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty);

    private static CuratedWorkout? PickCurated(RecommendationInput input, WorkoutRecommendationSpec spec)
    {
        var excluded = new HashSet<string>(spec.ExcludedTechniqueIds, StringComparer.Ordinal);
        var ruleset = SportRuleset.Find(spec.Sport, spec.RulesetId) ?? SportRuleset.DefaultFor(spec.Sport);
        return input.CuratedWorkouts
            .Where(c => c.Plan.Sport == spec.Sport
                && c.Plan.TrainingMode == spec.TrainingMode
                && c.Plan.Objective == spec.Objective
                && c.Plan.SkillLevel <= spec.SkillLevel
                && !UsesExcludedTechnique(c.Plan, excluded)
                && AllLegal(c.Plan, ruleset))
            .OrderByDescending(c => c.Plan.SkillLevel)
            .ThenBy(c => LastDone(input.History, c.Plan.Id))
            .ThenBy(c => c.Plan.Id, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    private static DateTimeOffset LastDone(IReadOnlyList<WorkoutHistoryEntry> history, string planId) =>
        history.Where(h => string.Equals(h.WorkoutPlanId, planId, StringComparison.Ordinal))
            .Select(h => h.CompletedAt)
            .DefaultIfEmpty(DateTimeOffset.MinValue)
            .Max();

    /// <summary>A curated plan fits the specification only if every technique it calls is legal under the specification's ruleset (curated rulesetId strings are not compared: their naming is owned by the published catalog).</summary>
    private static bool AllLegal(WorkoutPlan plan, SportRuleset ruleset) =>
        PureWorkoutTimeline.AllDrills(plan).SelectMany(d => d.Techniques)
            .All(t => TechniqueCatalog.Default.TryGet(t.TechniqueId, out var definition) && ruleset.IsLegal(definition));

    private static bool UsesExcludedTechnique(WorkoutPlan plan, HashSet<string> excluded) =>
        excluded.Count > 0
        && PureWorkoutTimeline.AllDrills(plan).SelectMany(d => d.Techniques).Any(t => excluded.Contains(t.TechniqueId));
}
