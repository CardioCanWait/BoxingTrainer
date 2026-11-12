using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Recommendations;

/// <summary>
/// The "Recommended for You" result: the <see cref="Spec"/> that was derived from the user's history, preferences and adaptation profile, why it was chosen
/// (<see cref="Reason"/>) and, when one exists, a ready <see cref="Plan"/>. A <see cref="RecommendationSource.Starter"/> or <see cref="RecommendationSource.Curated"/>
/// recommendation always carries a plan; <see cref="RecommendationSource.NeedsGeneration"/> never does and the caller asks a workout generator to realise the spec.
/// Consumed by the home screen and the survey flow.
/// </summary>
public sealed record WorkoutRecommendation
{
    /// <summary>Creates a recommendation; throws <see cref="DomainValidationException"/> when the plan does not match the source.</summary>
    public WorkoutRecommendation(RecommendationSource source, RecommendationReason reason, WorkoutRecommendationSpec spec, WorkoutPlan? plan)
    {
        Source = Guard.Defined(source, nameof(source));
        Reason = Guard.Defined(reason, nameof(reason));
        Spec = spec ?? throw new DomainValidationException("spec is required.");
        if (source == RecommendationSource.NeedsGeneration != (plan is null))
        {
            throw new DomainValidationException("A plan is required for starter and curated recommendations and forbidden when generation is needed.");
        }

        Plan = plan;
    }

    /// <summary>Where the plan comes from.</summary>
    public RecommendationSource Source { get; }

    /// <summary>Why the objective was chosen.</summary>
    public RecommendationReason Reason { get; }

    /// <summary>The workout that should be offered.</summary>
    public WorkoutRecommendationSpec Spec { get; }

    /// <summary>A ready plan, or null when <see cref="Source"/> is <see cref="RecommendationSource.NeedsGeneration"/>.</summary>
    public WorkoutPlan? Plan { get; }
}
