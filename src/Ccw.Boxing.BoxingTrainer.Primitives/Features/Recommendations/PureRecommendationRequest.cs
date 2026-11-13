using Ccw.Boxing.BoxingTrainer.Domain.Planning;
using Ccw.Boxing.BoxingTrainer.Domain.Recommendations;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Catalog;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Recommendations;

/// <summary>
/// Converts a recommendation that still needs generation into a planner request, and derives the per-day seed so the recommended workout stays the same
/// all day (reopening the app shows the same card) but changes tomorrow.
/// </summary>
public static class PureRecommendationRequest
{
    /// <summary>The seed for a calendar day: whole days since the Unix epoch in UTC.</summary>
    public static int SeedForDay(DateTimeOffset now) => (int)(now.UtcDateTime.Date - DateTime.UnixEpoch).TotalDays;

    /// <summary>Stable id of a generated recommended workout.</summary>
    public static string PlanId(WorkoutRecommendationSpec spec, int seed)
    {
        ArgumentNullException.ThrowIfNull(spec);
        return $"recommended-{spec.Sport.ToString().ToLowerInvariant()}-{spec.TrainingMode.ToString().ToLowerInvariant()}-{spec.Objective.ToString().ToLowerInvariant()}-{seed}";
    }

    /// <summary>Builds the planner request that realises the recommendation spec.</summary>
    public static WorkoutPlanRequest ToRequest(WorkoutRecommendationSpec spec, int seed)
    {
        ArgumentNullException.ThrowIfNull(spec);
        return new WorkoutPlanRequest(
            spec.Sport,
            spec.SkillLevel,
            spec.Objective,
            spec.Objective is WorkoutObjective.Technique or WorkoutObjective.FightOriented ? ProgressionStrategy.TechnicalProgression : ProgressionStrategy.IndependentFocusRounds,
            spec.RoundCount,
            spec.RoundDuration,
            spec.Intensity,
            seed,
            spec.RulesetId,
            spec.TrainingMode,
            emphasis: PureExclusionEmphasis.For(spec.ExcludedTechniqueIds));
    }
}
