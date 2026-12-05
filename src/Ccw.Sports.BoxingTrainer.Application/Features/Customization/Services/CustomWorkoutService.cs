using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Customization.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Recommendations;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Customization.Services;

/// <summary>
/// Backs the optional customization screen: offers defaults from the user's preferences and plans the chosen workout, applying the chosen rest after planning.
/// Throws <see cref="DomainValidationException"/> when the choices cannot be planned (for example too many restrictions), which the screen reports.
/// </summary>
public sealed class CustomWorkoutService(UserPreferencesService preferences, WorkoutPlanningService planning, TimeProvider time, FeedbackAdaptationService adaptation)
{
    /// <summary>Returns the starting values: the user's sports and their weapons, equipment mode, excluded techniques and warm-up and cool-down choice with a balanced workout.</summary>
    public async Task<CustomWorkoutOptions> Handle(GetCustomWorkoutDefaultsQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var prefs = await preferences.Handle(new GetUserPreferencesQuery(), ct).ConfigureAwait(false);
        return PureCustomWorkoutRequest.Defaults(prefs.Sports, prefs.TrainingMode, prefs.ExcludedTechniqueIds) with
        {
            IncludeWarmUp = prefs.IncludeWarmUp,
            IncludeCoolDown = prefs.IncludeCoolDown,
        };
    }

    /// <summary>Returns the choices that describe the given workout, with the user's excluded techniques carried over, to prefill the customization screen from it.</summary>
    public async Task<CustomWorkoutOptions> Handle(GetCustomWorkoutForPlanQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var defaults = await Handle(new GetCustomWorkoutDefaultsQuery(), ct).ConfigureAwait(false);
        return PureCustomWorkoutRequest.FromPlan(query.Plan, defaults);
    }

    /// <summary>Plans the customized workout.</summary>
    public async Task<WorkoutPlan> Handle(PlanCustomWorkoutQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var options = PureCustomWorkoutRequest.Clamp(query.Options);
        var seed = PureRecommendationRequest.SeedForDay(time.GetUtcNow());
        var settings = await adaptation.Handle(new GetAdaptationProfileQuery(), ct).ConfigureAwait(false);
        var request = PureCustomWorkoutRequest.ToRequest(options, seed).WithComboLengthStep(settings.ComboLengthStep);
        var planned = planning.Handle(new PlanWorkoutQuery(request, $"custom-{options.Sport.ToString().ToLowerInvariant()}-{options.Objective.ToString().ToLowerInvariant()}-{seed}"));
        return PureWorkoutRestOverride.Apply(planned.Plan, options.Rest);
    }
}
