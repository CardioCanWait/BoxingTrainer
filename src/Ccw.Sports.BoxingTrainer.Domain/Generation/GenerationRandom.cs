using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// Small seeded SplitMix64 generator used by every generator. It is implemented here instead of using
/// <see cref="Random"/> because its sequence is specified, so a seed reproduces the same workout on every runtime and
/// after framework upgrades. <see cref="Fork"/> derives an independent stream from a label so that adding draws to one
/// drill does not shift the draws of another. Not thread-safe; instances are created per generation run.
/// </summary>
public sealed class GenerationRandom
{
    private readonly ulong _key;
    private ulong _state;

    /// <summary>Creates a generator from a seed.</summary>
    public GenerationRandom(int seed)
        : this(unchecked((ulong)(uint)seed) * 0x9E3779B97F4A7C15UL)
    {
    }

    private GenerationRandom(ulong key)
    {
        _key = key;
        _state = key;
    }

    /// <summary>Next 64 random bits.</summary>
    public ulong NextUInt64()
    {
        _state = unchecked(_state + 0x9E3779B97F4A7C15UL);
        var z = _state;
        z = unchecked((z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL);
        z = unchecked((z ^ (z >> 27)) * 0x94D049BB133111EBUL);
        return z ^ (z >> 31);
    }

    /// <summary>Uniform integer in [0, <paramref name="exclusiveMax"/>).</summary>
    public int NextInt(int exclusiveMax)
    {
        if (exclusiveMax <= 0)
        {
            throw new DomainValidationException("exclusiveMax must be positive.");
        }

        return (int)(NextUInt64() % (ulong)exclusiveMax);
    }

    /// <summary>Uniform integer in [<paramref name="min"/>, <paramref name="max"/>] inclusive.</summary>
    public int NextInt(int min, int max)
    {
        if (max < min)
        {
            throw new DomainValidationException("max must not be less than min.");
        }

        var width = (ulong)((long)max - min + 1);
        return (int)(min + (long)(NextUInt64() % width));
    }

    /// <summary>
    /// Creates an independent stream for <paramref name="label"/> (a stable name or index). The child depends only on this
    /// generator's immutable key and the label, never on how many values were drawn, so stream assignment is independent of call order.
    /// </summary>
    public GenerationRandom Fork(string label)
    {
        ArgumentNullException.ThrowIfNull(label);
        var hash = 14695981039346656037UL;
        foreach (var ch in label)
        {
            hash = unchecked((hash ^ ch) * 1099511628211UL);
        }

        var mixer = new GenerationRandom(unchecked(_key ^ hash));
        return new GenerationRandom(mixer.NextUInt64());
    }
}
