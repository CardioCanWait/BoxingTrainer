using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Recommendations;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;

/// <summary>
/// Backs the template catalog screen: lists the built-in templates by group, switches between the sports the user trains and plans a template on the picked
/// sport with the equipment mode in the user's preferences. The catalog itself is static data; planning and the sport pick touch preferences.
/// </summary>
public sealed class WorkoutCatalogService(UserPreferencesService preferences, WorkoutPlanningService planning, TimeProvider time, FeedbackAdaptationService adaptation)
{
    /// <summary>Returns the templates grouped by <see cref="TemplateGroup"/> in display order.</summary>
    public ImmutableArray<IGrouping<TemplateGroup, WorkoutTemplate>> Handle(GetTemplateCatalogQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return [.. PureWorkoutTemplateCatalog.All.GroupBy(t => t.Group)];
    }

    /// <summary>Returns the sports the user trains and the one templates are planned for.</summary>
    public async Task<TemplateSports> Handle(GetTemplateSportsQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var prefs = await preferences.Handle(new GetUserPreferencesQuery(), ct).ConfigureAwait(false);
        return new TemplateSports(prefs.Sports, prefs.TemplateSport);
    }

    /// <summary>Picks the sport templates are planned for; throws <see cref="ArgumentException"/> for a sport the user does not train.</summary>
    public async Task Handle(SelectTemplateSportCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await preferences.Handle(
            new ChangeUserPreferencesCommand(current => current.Sports.Contains(command.Sport)
                ? current.WithTemplateSport(command.Sport)
                : throw new ArgumentException($"The user does not train {command.Sport}.", nameof(command))),
            ct).ConfigureAwait(false);
    }

    /// <summary>Plans the template; throws <see cref="ArgumentException"/> for an unknown template id.</summary>
    public async Task<WorkoutPlan> Handle(PlanTemplateWorkoutQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var template = PureWorkoutTemplateCatalog.Find(query.TemplateId)
            ?? throw new ArgumentException($"Unknown workout template '{query.TemplateId}'.", nameof(query));
        var prefs = await preferences.Handle(new GetUserPreferencesQuery(), ct).ConfigureAwait(false);
        var sport = query.Sport ?? prefs.TemplateSport;
        if (!prefs.Sports.Contains(sport))
        {
            throw new ArgumentException($"The user does not train {sport}.", nameof(query));
        }

        var planningPreferences = query.Sport is null ? prefs : prefs.WithTemplateSport(sport);
        var seed = query.Seed ?? PureRecommendationRequest.SeedForDay(time.GetUtcNow());
        var request = PureWorkoutTemplateCatalog.ToRequest(template, planningPreferences, seed);
        var settings = await adaptation.Handle(new GetAdaptationProfileQuery(), ct).ConfigureAwait(false);
        return planning.Handle(new PlanWorkoutQuery(request.WithComboLengthStep(settings.ComboLengthStep), PureWorkoutTemplateCatalog.PlanId(template, planningPreferences, seed), template.Id)).Plan;
    }
}
