using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Catalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Home.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Home;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Home.Services;

/// <summary>Builds the Home hero and compact cards from current curated workouts and templates for the user's sports, selecting them by local day.</summary>
public sealed class DailyHomeWorkoutProposalService(
    CuratedCatalogService curated,
    WorkoutCatalogService catalog,
    UserPreferencesService preferences,
    TimeProvider time)
{
    /// <summary>Returns up to five unique, daily-stable workout plans, using the current offline curated catalog and built-in templates.</summary>
    public async Task<DailyHomeWorkoutProposals> Handle(GetDailyHomeWorkoutProposalsQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var localDate = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var seed = localDate.DayNumber;
        var sports = (await preferences.Handle(new GetUserPreferencesQuery(), ct).ConfigureAwait(false)).Sports;
        var curatedWorkouts = await curated.Handle(new GetCuratedWorkoutsQuery(), ct).ConfigureAwait(false);
        var groups = catalog.Handle(new GetTemplateCatalogQuery());
        var templates = groups.SelectMany(group => group).ToArray();
        var candidates = curatedWorkouts
            .Select(workout => new HomeWorkoutProposalCandidate(
                $"curated:{workout.Plan.Id}", workout.Plan.Sport, workout.Plan.Objective, HomeWorkoutProposalSource.Curated, null))
            .Concat(templates.SelectMany(template => sports.Select(sport => new HomeWorkoutProposalCandidate(
                $"template:{sport}:{template.Id}", sport, template.Objective, HomeWorkoutProposalSource.Template, template.Id))))
            .ToArray();
        var selected = PureDailyHomeWorkoutProposals.Select(candidates, sports, localDate);
        var curatedById = curatedWorkouts.ToDictionary(workout => $"curated:{workout.Plan.Id}", workout => workout.Plan, StringComparer.Ordinal);
        var plans = new List<WorkoutPlan>(selected.Count);
        foreach (var candidate in selected)
        {
            if (candidate.Source == HomeWorkoutProposalSource.Curated)
            {
                plans.Add(curatedById[candidate.Id]);
                continue;
            }

            plans.Add(await catalog.Handle(new PlanTemplateWorkoutQuery(candidate.TemplateId!, candidate.Sport, seed), ct).ConfigureAwait(false));
        }

        return new DailyHomeWorkoutProposals(plans);
    }
}
