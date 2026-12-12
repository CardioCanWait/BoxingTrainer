using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Home;

/// <summary>Deterministically selects unique Home workout proposals from eligible catalog entries, rotating selected sports and sources for a local calendar day.</summary>
public static class PureDailyHomeWorkoutProposals
{
    /// <summary>The Home hero and compact card count together.</summary>
    public const int ProposalCount = 5;

    /// <summary>Selects up to five unique proposals in a stable daily order.</summary>
    public static IReadOnlyList<HomeWorkoutProposalCandidate> Select(
        IReadOnlyList<HomeWorkoutProposalCandidate> candidates,
        IReadOnlyList<CombatSport> selectedSports,
        DateOnly localDate)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(selectedSports);

        var sports = selectedSports.Distinct().ToArray();
        if (sports.Length == 0)
        {
            return [];
        }

        var byGroup = candidates
            .Where(candidate => sports.Contains(candidate.Sport))
            .GroupBy(candidate => (candidate.Sport, candidate.Source))
            .ToDictionary(group => group.Key, group => group.OrderBy(candidate => candidate.Id, StringComparer.Ordinal).ToArray());
        var start = (int)((uint)localDate.DayNumber % (uint)sports.Length);
        var sportOrder = Enumerable.Range(0, sports.Length).Select(index => sports[(index + start) % sports.Length]).ToArray();
        var activeSources = byGroup.Keys.Select(key => key.Source).Distinct().Count();
        var heroCycleLength = sports.Length * Math.Max(activeSources, 1);
        var rotationCycle = (uint)(localDate.DayNumber / heroCycleLength);
        HomeWorkoutProposalSource[] sourceOrder = (localDate.DayNumber / sports.Length) % 2 == 0
            ? [HomeWorkoutProposalSource.Template, HomeWorkoutProposalSource.Curated]
            : [HomeWorkoutProposalSource.Curated, HomeWorkoutProposalSource.Template];
        var groupOrder = (
            from sport in sportOrder
            from source in sourceOrder
            select (sport, source)).ToArray();
        var used = new HashSet<string>(StringComparer.Ordinal);
        var usedObjectives = new HashSet<WorkoutObjective>();
        var result = new List<HomeWorkoutProposalCandidate>(ProposalCount);

        AddProposals(preferUniqueObjectives: true);
        if (result.Count < ProposalCount)
        {
            AddProposals(preferUniqueObjectives: false);
        }

        if (result.FirstOrDefault(candidate => result.Count(item => item.Objective == candidate.Objective) > 1) is { } repeatedFocus)
        {
            result.Remove(repeatedFocus);
            result.Insert(0, repeatedFocus);
        }

        return result;

        void AddProposals(bool preferUniqueObjectives)
        {
            for (var pass = 0; pass < ProposalCount && result.Count < ProposalCount; pass++)
            {
                if (!AddRound(preferUniqueObjectives))
                {
                    return;
                }
            }
        }

        bool AddRound(bool preferUniqueObjectives)
        {
            var countBefore = result.Count;
            foreach (var (sport, source) in groupOrder)
            {
                if (!byGroup.TryGetValue((sport, source), out var group) || group.Length == 0)
                {
                    continue;
                }

                var offset = (int)(rotationCycle % (uint)group.Length);
                var candidate = group.Skip(offset).Concat(group.Take(offset)).FirstOrDefault(candidate =>
                {
                    return !used.Contains(candidate.Id) && (!preferUniqueObjectives || !usedObjectives.Contains(candidate.Objective));
                });
                if (candidate is null)
                {
                    continue;
                }

                used.Add(candidate.Id);
                usedObjectives.Add(candidate.Objective);
                result.Add(candidate);
                if (result.Count == ProposalCount)
                {
                    return true;
                }
            }

            return result.Count > countBefore;
        }
    }
}
