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
        var used = new HashSet<string>(StringComparer.Ordinal);
        var usedObjectives = new HashSet<(CombatSport Sport, WorkoutObjective Objective)>();
        var result = new List<HomeWorkoutProposalCandidate>(ProposalCount);

        AddProposals(preferUniqueObjectives: true);
        if (result.Count < ProposalCount)
        {
            AddProposals(preferUniqueObjectives: false);
        }

        return result;

        void AddProposals(bool preferUniqueObjectives)
        {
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

                        var offset = (int)(rotationCycle % (uint)group.Length);
                        for (var index = 0; index < group.Length; index++)
                        {
                            var candidate = group[(index + offset) % group.Length];
                            var objective = (candidate.Sport, candidate.Objective);
                            if (used.Contains(candidate.Id) || preferUniqueObjectives && usedObjectives.Contains(objective))
                            {
                                continue;
                            }

                            used.Add(candidate.Id);
                            usedObjectives.Add(objective);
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
        }
    }
}
