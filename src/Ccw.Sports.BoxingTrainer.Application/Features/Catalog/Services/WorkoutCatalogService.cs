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
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;

/// <summary>
/// Backs workout generation actions: exposes one recipe per focus, lists every catalog sport for browsing, and plans on the picked sport with
/// the shared focus defaults and the user's equipment and technique preferences. Generation is offered only for sports enabled in Training Settings.
/// Explicit generation gets a fresh seed; daily proposals pass their stable seed.
/// </summary>
public sealed class WorkoutCatalogService(UserPreferencesService preferences, WorkoutPlanningService planning, FeedbackAdaptationService adaptation)
{
    /// <summary>Returns one generation recipe per canonical focus.</summary>
    public ImmutableArray<WorkoutTemplate> Handle(GetTemplateCatalogQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return PureWorkoutTemplateCatalog.All;
    }

    /// <summary>Returns every sport available for browsing, the preferred sport, and the sports enabled for generation.</summary>
    public async Task<TemplateSports> Handle(GetTemplateSportsQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var prefs = await preferences.Handle(new GetUserPreferencesQuery(), ct).ConfigureAwait(false);
        return new TemplateSports(Enum.GetValues<CombatSport>(), prefs.TemplateSport, prefs.Sports);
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
        var seed = query.Seed ?? Random.Shared.Next();
        var options = PureWorkoutTemplateCatalog.ToOptions(template, planningPreferences);
        var request = PureCustomWorkoutRequest.ToRequest(options, seed);
        var settings = await adaptation.Handle(new GetAdaptationProfileQuery(), ct).ConfigureAwait(false);
        var plan = planning.Handle(new PlanWorkoutQuery(request.WithComboLengthStep(settings.ComboLengthStep), PureWorkoutTemplateCatalog.PlanId(template, planningPreferences, seed), template.Id)).Plan;
        return PureWorkoutRestOverride.Apply(plan, options.Rest);
    }
}
