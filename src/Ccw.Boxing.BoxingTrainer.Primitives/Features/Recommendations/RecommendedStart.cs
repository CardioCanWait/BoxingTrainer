using Ccw.Boxing.BoxingTrainer.Domain.Recommendations;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Recommendations;

/// <summary>The recommendation shown on the home screen together with the concrete plan that starts when the user taps the card.</summary>
/// <param name="Recommendation">Why and from where the workout was recommended.</param>
/// <param name="Plan">The playable plan: the recommendation's own plan, or one planned from its spec.</param>
public sealed record RecommendedStart(WorkoutRecommendation Recommendation, WorkoutPlan Plan);
