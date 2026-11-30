using Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;

namespace Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Services;

/// <summary>
/// Backs the curated workouts screen: the stored curated workouts from <see cref="CuratedCatalogService"/>, narrowed to the sports in the user's preferences
/// by <see cref="PureCuratedSportFilter"/> unless every sport is asked for. Storage problems with the preferences propagate.
/// </summary>
public sealed class CuratedBrowseService(CuratedCatalogService curated, UserPreferencesService preferences)
{
    /// <summary>Returns the curated workouts to list.</summary>
    public async Task<CuratedBrowse> Handle(GetCuratedBrowseQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var workouts = await curated.Handle(new GetCuratedWorkoutsQuery(), ct).ConfigureAwait(false);
        var prefs = await preferences.Handle(new GetUserPreferencesQuery(), ct).ConfigureAwait(false);
        return PureCuratedSportFilter.Browse(workouts, prefs.Sports, query.ShowAllSports);
    }
}
