namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>Deterministic weighted choice over an ordered candidate list: the same list, weights and random stream always yield the same pick.</summary>
public static class WeightedPicker
{
    /// <summary>Picks one candidate with probability proportional to its weight, ignoring non-positive weights; returns false when none is eligible.</summary>
    public static bool TryPick<T>(GenerationRandom random, IReadOnlyList<T> candidates, Func<T, int> weight, out T picked)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(weight);

        long total = 0;
        var weights = new int[candidates.Count];
        for (var i = 0; i < candidates.Count; i++)
        {
            weights[i] = Math.Max(0, weight(candidates[i]));
            total += weights[i];
        }

        if (total == 0)
        {
            picked = default!;
            return false;
        }

        var roll = (long)(random.NextUInt64() % (ulong)total);
        for (var i = 0; i < weights.Length; i++)
        {
            if (roll < weights[i])
            {
                picked = candidates[i];
                return true;
            }

            roll -= weights[i];
        }

        throw new InvalidOperationException("Unreachable: roll is below the total weight.");
    }
}
