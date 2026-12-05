using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Customization.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Customization.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Home.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Recommendations.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Recommendations.Services;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Home;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Recommendations;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Sports;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Home.Services;

/// <summary>
/// Backs the home screen: turns the recommendation into a playable plan. A starter or curated recommendation already carries its plan; one that needs generation
/// is planned here from its spec with a per-day seed, so the card shows the same workout all day, and the spec's rest is applied to the plan. It also plans the goal cards (technique, coordination, high intensity, aerobic) on top of the user's own defaults; the recommendation and the cards take the chosen sports in turn, the recommendation first.
/// </summary>
public sealed class HomeService(RecommendationService recommendations, WorkoutPlanningService planning, TimeProvider time, CustomWorkoutService custom, FeedbackAdaptationService adaptation)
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
        var settings = await adaptation.Handle(new GetAdaptationProfileQuery(), ct).ConfigureAwait(false);
        var request = PureRecommendationRequest.ToRequest(recommendation.Spec, seed).WithComboLengthStep(settings.ComboLengthStep);
        var planned = planning.Handle(new PlanWorkoutQuery(request, PureRecommendationRequest.PlanId(recommendation.Spec, seed)));
        return new RecommendedStart(recommendation, PureWorkoutRestOverride.Apply(planned.Plan, recommendation.Spec.RestDuration));
    }

    /// <summary>Returns the goal-based workouts for the home cards, each planned for its turn's sport with the user's equipment and excluded techniques and a per-day seed.</summary>
    public async Task<IReadOnlyList<GoalWorkout>> Handle(GetGoalWorkoutsQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var defaults = await custom.Handle(new GetCustomWorkoutDefaultsQuery(), ct).ConfigureAwait(false);
        var goals = new List<GoalWorkout>(PureHomeGoals.Goals.Count);
        foreach (var goal in PureHomeGoals.Goals)
        {
            // The recommendation takes the first turn, so the first goal card takes the second.
            var sport = PureSportSelection.Turn(defaults.ChosenSports, goals.Count + 1);
            var plan = await custom.Handle(new PlanCustomWorkoutQuery(PureHomeGoals.ToOptions(defaults, goal, sport)), ct).ConfigureAwait(false);
            goals.Add(new GoalWorkout(goal.Objective, plan));
        }

        return goals;
    }
}
