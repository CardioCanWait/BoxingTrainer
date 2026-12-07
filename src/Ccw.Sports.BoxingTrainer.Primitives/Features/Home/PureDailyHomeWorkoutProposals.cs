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
        HomeWorkoutProposalSource[] sourceOrder = localDate.DayNumber % 2 == 0
            ? [HomeWorkoutProposalSource.Template, HomeWorkoutProposalSource.Curated]
            : [HomeWorkoutProposalSource.Curated, HomeWorkoutProposalSource.Template];
        var used = new HashSet<string>(StringComparer.Ordinal);
        var usedObjectives = new HashSet<(CombatSport Sport, WorkoutObjective Objective)>();
        var result = new List<HomeWorkoutProposalCandidate>(ProposalCount);

        while (result.Count < ProposalCount)
        {
            var added = false;
            foreach (var sport in sportOrder)
            {
                foreach (var source in sourceOrder)
                {
                    if (!byGroup.TryGetValue((sport, source), out var group) || group.Length == 0)
                    {
                        continue;
                    }

                    var offset = (int)((uint)localDate.DayNumber % (uint)group.Length);
                    for (var index = 0; index < group.Length; index++)
                    {
                        var candidate = group[(index + offset) % group.Length];
                        if (used.Contains(candidate.Id) || !usedObjectives.Add((candidate.Sport, candidate.Objective)))
                        {
                            continue;
                        }

                        used.Add(candidate.Id);
                        result.Add(candidate);
                        added = true;
                        break;
                    }

                    if (result.Count == ProposalCount)
                    {
                        break;
                    }
                }

                if (result.Count == ProposalCount)
                {
                    break;
                }
            }

            if (!added)
            {
                break;
            }
        }

        return result;
    }
}
