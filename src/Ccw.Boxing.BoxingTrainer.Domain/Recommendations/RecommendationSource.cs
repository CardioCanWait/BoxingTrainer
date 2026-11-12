namespace Ccw.Boxing.BoxingTrainer.Domain.Recommendations;

/// <summary>Where the plan of a <see cref="WorkoutRecommendation"/> comes from.</summary>
public enum RecommendationSource
{
    /// <summary>The built-in beginner workout offered to a user without history.</summary>
    Starter = 1,

    /// <summary>An existing curated workout that fits the recommended specification; it is used as published (curated workouts are not personalised).</summary>
    Curated = 2,

    /// <summary>No ready plan exists; the specification describes the workout a generator should build.</summary>
    NeedsGeneration = 3,
}
