using System.Collections.Immutable;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Validation;

/// <summary>
/// Plain, deterministic measurements of a <see cref="WorkoutPlan"/>: durations (total, training, planned work, rest, idle), block and drill counts,
/// technique usage (calls, distinct techniques, per-category counts, the share of the most used technique), difficulty and finisher counts. They feed
/// <see cref="WorkoutQualityScorer"/> and are exported alongside the plan so a reviewer sees the numbers the score is based on. Computed only by <see cref="From"/>.
/// </summary>
public sealed record WorkoutMetrics
{
    private WorkoutMetrics()
    {
    }

    /// <summary>Total duration including warm-up, rests and cooldown.</summary>
    public TimeSpan TotalDuration { get; private init; }

    /// <summary>Summed length of the training rounds only.</summary>
    public TimeSpan TrainingDuration { get; private init; }

    /// <summary>Time covered by drills or interval work periods in all blocks.</summary>
    public TimeSpan WorkDuration { get; private init; }

    /// <summary>Rest between blocks (the unplayed rest after the last block is excluded).</summary>
    public TimeSpan RestDuration { get; private init; }

    /// <summary>Round time not covered by any drill or interval.</summary>
    public TimeSpan IdleDuration { get; private init; }

    /// <summary>Number of training rounds.</summary>
    public int RoundCount { get; private init; }

    /// <summary>Number of drills in all blocks.</summary>
    public int DrillCount { get; private init; }

    /// <summary>Number of technique calls in all drills (a technique counts once per drill occurrence).</summary>
    public int TechniqueCallCount { get; private init; }

    /// <summary>Number of different techniques used in the training rounds.</summary>
    public int DistinctTechniqueCount { get; private init; }

    /// <summary>Technique calls per category in the training rounds, keyed by category name.</summary>
    public ImmutableSortedDictionary<string, int> CategoryCounts { get; private init; } = ImmutableSortedDictionary<string, int>.Empty;

    /// <summary>Share (0 to 1) of the most frequently called technique in the training rounds.</summary>
    public double MaxTechniqueShare { get; private init; }

    /// <summary>Mean relative difficulty of the training rounds.</summary>
    public double MeanRoundDifficulty { get; private init; }

    /// <summary>Number of finisher drills.</summary>
    public int FinisherCount { get; private init; }

    /// <summary>Rest divided by work time of the training rounds; zero when there is no work.</summary>
    public double RestToWorkRatio => WorkDuration <= TimeSpan.Zero ? 0d : RestDuration / WorkDuration;

    /// <summary>Measures a workout.</summary>
    public static WorkoutMetrics From(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var blocks = new[] { plan.WarmUp }.Concat(plan.Rounds).Append(plan.CoolDown).Where(r => r is not null).Select(r => r!).ToList();

        var work = TimeSpan.Zero;
        var idle = TimeSpan.Zero;
        var rest = TimeSpan.Zero;
        for (var i = 0; i < blocks.Count; i++)
        {
            var used = blocks[i].Intervals is not null ? blocks[i].Intervals!.TotalDuration : blocks[i].Drills.Aggregate(TimeSpan.Zero, (sum, d) => sum + d.Duration);
            work += used;
            idle += blocks[i].Duration - used;
            rest += i < blocks.Count - 1 ? blocks[i].RestAfter : TimeSpan.Zero;
        }

        var calls = plan.Rounds.SelectMany(r => r.Drills).SelectMany(d => d.Techniques).ToList();
        var counts = calls.GroupBy(c => c.TechniqueId, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        return new WorkoutMetrics
        {
            TotalDuration = plan.TotalDuration,
            TrainingDuration = plan.Rounds.Aggregate(TimeSpan.Zero, (sum, r) => sum + r.Duration),
            WorkDuration = work,
            RestDuration = rest,
            IdleDuration = idle,
            RoundCount = plan.Rounds.Length,
            DrillCount = blocks.Sum(b => b.Drills.Length),
            TechniqueCallCount = blocks.SelectMany(b => b.Drills).Sum(d => d.Techniques.Length),
            DistinctTechniqueCount = counts.Count,
            CategoryCounts = calls.GroupBy(c => c.Category.ToString(), StringComparer.Ordinal).ToImmutableSortedDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal),
            MaxTechniqueShare = calls.Count == 0 ? 0d : counts.Values.Max() / (double)calls.Count,
            MeanRoundDifficulty = plan.Rounds.Average(r => r.RelativeDifficulty),
            FinisherCount = blocks.SelectMany(b => b.Drills).Count(d => d.IsFinisher),
        };
    }
}
