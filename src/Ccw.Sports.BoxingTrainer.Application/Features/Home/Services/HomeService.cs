using Ccw.Sports.BoxingTrainer.Application.Features.Home.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Recommendations.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Recommendations.Services;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Recommendations;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Home.Services;

/// <summary>
/// Backs the home screen: turns the recommendation into a playable plan. A starter or curated recommendation already carries its plan; one that needs generation
/// is planned here from its spec with a per-day seed, so the card shows the same workout all day, and the spec's rest is applied to the plan.
/// </summary>
public sealed class HomeService(RecommendationService recommendations, WorkoutPlanningService planning, TimeProvider time)
{
    /// <summary>Returns the recommended workout with a plan that can be started immediately.</summary>
    public async Task<RecommendedStart> Handle(GetRecommendedStartQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var recommendation = await recommendations.Handle(new GetRecommendedWorkoutQuery(), ct).ConfigureAwait(false);
        if (recommendation.Plan is not null)
        {
            return new RecommendedStart(recommendation, recommendation.Plan);
        }

        var seed = PureRecommendationRequest.SeedForDay(time.GetUtcNow());
        var request = PureRecommendationRequest.ToRequest(recommendation.Spec, seed);
        var planned = planning.Handle(new PlanWorkoutQuery(request, PureRecommendationRequest.PlanId(recommendation.Spec, seed)));
        return new RecommendedStart(recommendation, PureWorkoutRestOverride.Apply(planned.Plan, recommendation.Spec.RestDuration));
    }
}
