using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Recommendations;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;

/// <summary>
/// Backs the template catalog screen: lists the built-in templates by group and plans one of them on the sport and equipment mode in the user's preferences.
/// The catalog itself is static data; only planning touches preferences.
/// </summary>
public sealed class WorkoutCatalogService(UserPreferencesService preferences, WorkoutPlanningService planning, TimeProvider time)
{
    /// <summary>Returns the templates grouped by <see cref="TemplateGroup"/> in display order.</summary>
    public ImmutableArray<IGrouping<TemplateGroup, WorkoutTemplate>> Handle(GetTemplateCatalogQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return [.. PureWorkoutTemplateCatalog.All.GroupBy(t => t.Group)];
    }

    /// <summary>Plans the template; throws <see cref="ArgumentException"/> for an unknown template id.</summary>
    public async Task<WorkoutPlan> Handle(PlanTemplateWorkoutQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var template = PureWorkoutTemplateCatalog.Find(query.TemplateId)
            ?? throw new ArgumentException($"Unknown workout template '{query.TemplateId}'.", nameof(query));
        var prefs = await preferences.Handle(new GetUserPreferencesQuery(), ct).ConfigureAwait(false);
        var seed = PureRecommendationRequest.SeedForDay(time.GetUtcNow());
        var request = PureWorkoutTemplateCatalog.ToRequest(template, prefs, seed);
        return planning.Handle(new PlanWorkoutQuery(request, PureWorkoutTemplateCatalog.PlanId(template, prefs, seed))).Plan;
    }
}
