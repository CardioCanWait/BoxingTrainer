using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>
/// Narrows the curated workouts to the sports the user trains unless every sport is asked for, so other sports stay one choice away. Deterministic; used by
/// <c>CuratedBrowseService</c>.
/// </summary>
public static class PureCuratedSportFilter
{
    /// <summary>Filters <paramref name="workouts"/> by <paramref name="sports"/>, keeping their order.</summary>
    public static CuratedBrowse Browse(IReadOnlyList<CuratedWorkout> workouts, IReadOnlyList<CombatSport> sports, bool showAllSports)
    {
        ArgumentNullException.ThrowIfNull(workouts);
        ArgumentNullException.ThrowIfNull(sports);
        var chosen = workouts.Where(w => sports.Contains(w.Plan.Sport)).ToList();
        return new CuratedBrowse(showAllSports ? workouts : chosen, chosen.Count < workouts.Count);
    }
}
