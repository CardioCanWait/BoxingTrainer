using System.Collections.Immutable;

namespace Ccw.Sports.BoxingTrainer.Domain.Validation;

/// <summary>One weighted part of a <see cref="WorkoutQualityScore"/>.</summary>
/// <param name="Name">Stable component name such as <c>validity</c> or <c>variety</c>.</param>
/// <param name="Score">Component score from 0 to 100.</param>
/// <param name="Weight">Weight of the component in the total; all weights add up to 100.</param>
/// <param name="Detail">The measured values behind the score, for a human or LLM reviewer.</param>
public sealed record QualityComponent(string Name, double Score, int Weight, string Detail);

/// <summary>The deterministic quality verdict of one workout: a 0 to 100 total, its components and the metrics they were derived from.</summary>
/// <param name="Total">Weighted total, 0 to 100; capped below 50 when the workout has validation errors.</param>
/// <param name="Components">The weighted components.</param>
/// <param name="Metrics">The measurements behind the components.</param>
public sealed record WorkoutQualityScore(double Total, ImmutableArray<QualityComponent> Components, WorkoutMetrics Metrics);
