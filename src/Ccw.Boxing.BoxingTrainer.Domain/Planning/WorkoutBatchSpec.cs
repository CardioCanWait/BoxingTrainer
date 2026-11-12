using System.Collections.Immutable;
using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Planning;

/// <summary>
/// A matrix of workouts to plan in one go: every combination of ruleset, skill level, progression strategy, objective, round count and seed, all with the
/// same round length and intensity. <see cref="Expand"/> turns it into <see cref="WorkoutPlanRequest"/>s in a fixed nesting order with stable identifiers that are safe file names (letters, digits and hyphens only),
/// so the same spec always names and plans the same workouts. Used by the batch export that produces files for LLM-assisted sports-science review.
/// </summary>
public sealed record WorkoutBatchSpec
{
    /// <summary>Largest number of workouts one spec may describe, to keep a batch manageable.</summary>
    public const int MaxWorkouts = 5000;

    /// <summary>Creates a spec; every dimension needs at least one distinct value.</summary>
    public WorkoutBatchSpec(
        IEnumerable<SportRuleset> rulesets,
        IEnumerable<SkillLevel> skills,
        IEnumerable<ProgressionStrategy> strategies,
        IEnumerable<WorkoutObjective> objectives,
        IEnumerable<int> roundCounts,
        IEnumerable<int> seeds,
        TimeSpan roundDuration,
        int intensity)
    {
        Rulesets = Distinct(rulesets, nameof(rulesets));
        Skills = Distinct(skills, nameof(skills));
        Strategies = Distinct(strategies, nameof(strategies));
        Objectives = Distinct(objectives, nameof(objectives));
        RoundCounts = Distinct(roundCounts, nameof(roundCounts));
        Seeds = Distinct(seeds, nameof(seeds));
        RoundDuration = roundDuration;
        Intensity = intensity;

        // Fail early with the request's own messages instead of halfway through a batch.
        _ = new WorkoutPlanRequest(Rulesets[0].Sport, Skills[0], Objectives[0], Strategies[0], RoundCounts.Min(), RoundDuration, Intensity, Seeds[0]);
        _ = new WorkoutPlanRequest(Rulesets[0].Sport, Skills[0], Objectives[0], Strategies[0], RoundCounts.Max(), RoundDuration, Intensity, Seeds[0]);

        var count = (long)Rulesets.Length * Skills.Length * Strategies.Length * Objectives.Length * RoundCounts.Length * Seeds.Length;
        if (count > MaxWorkouts)
        {
            throw new DomainValidationException($"The batch describes {count} workouts, more than the limit of {MaxWorkouts}.");
        }

        Count = (int)count;
    }

    /// <summary>Rulesets (and through them sports) to cover.</summary>
    public ImmutableArray<SportRuleset> Rulesets { get; }

    /// <summary>Skill levels to cover.</summary>
    public ImmutableArray<SkillLevel> Skills { get; }

    /// <summary>Progression strategies to cover.</summary>
    public ImmutableArray<ProgressionStrategy> Strategies { get; }

    /// <summary>Objectives to cover.</summary>
    public ImmutableArray<WorkoutObjective> Objectives { get; }

    /// <summary>Training round counts to cover.</summary>
    public ImmutableArray<int> RoundCounts { get; }

    /// <summary>Random seeds to cover.</summary>
    public ImmutableArray<int> Seeds { get; }

    /// <summary>Length of every training round.</summary>
    public TimeSpan RoundDuration { get; }

    /// <summary>Workout intensity, 1 to 10.</summary>
    public int Intensity { get; }

    /// <summary>Number of workouts the spec describes.</summary>
    public int Count { get; }

    /// <summary>The requests of the matrix with their identifiers, in a stable order (ruleset, skill, strategy, objective, round count, seed).</summary>
    public IEnumerable<(string Id, WorkoutPlanRequest Request)> Expand()
    {
        foreach (var ruleset in Rulesets)
        {
            foreach (var skill in Skills)
            {
                foreach (var strategy in Strategies)
                {
                    foreach (var objective in Objectives)
                    {
                        foreach (var rounds in RoundCounts)
                        {
                            foreach (var seed in Seeds)
                            {
                                var id = SafeId($"{ruleset.Sport}-{ruleset.Id}-{skill}-{strategy}-{objective}-r{rounds}-i{Intensity}-s{seed}");
                                yield return (id, new WorkoutPlanRequest(ruleset.Sport, skill, objective, strategy, rounds, RoundDuration, Intensity, seed, ruleset.Id));
                            }
                        }
                    }
                }
            }
        }
    }

    /// <summary>Lower-cases the id and replaces everything but letters, digits and hyphens, so an id is always a safe leaf file name.</summary>
    private static string SafeId(string raw) =>
        string.Concat(raw.ToLowerInvariant().Select(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' ? c : '-'));

    private static ImmutableArray<T> Distinct<T>(IEnumerable<T> values, string name)
    {
        var list = (values ?? throw new DomainValidationException($"{name} must not be null.")).Distinct().ToImmutableArray();
        return list.IsEmpty ? throw new DomainValidationException($"{name} must contain at least one value.") : list;
    }
}
