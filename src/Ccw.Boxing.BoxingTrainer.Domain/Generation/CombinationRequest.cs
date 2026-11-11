using System.Collections.Immutable;
using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Generation;

/// <summary>
/// Constraints for one <see cref="CombinationGenerator"/> call: length bounds, techniques the sequence must contain
/// (the generator places a stance-changing technique twice so the combination ends in the stance it started in),
/// and whether the sequence will be repeated back to back (<see cref="Loopable"/>), which additionally requires the
/// last technique to flow into the first.
/// </summary>
public sealed record CombinationRequest
{
    /// <summary>Creates a validated request.</summary>
    public CombinationRequest(int minLength, int maxLength, bool loopable, IEnumerable<TechniqueDefinition>? required = null, bool loopablePrefixes = false)
    {
        MinLength = Guard.InRange(minLength, 1, 12, nameof(minLength));
        MaxLength = Guard.InRange(maxLength, minLength, 12, nameof(maxLength));
        LoopablePrefixes = loopablePrefixes;
        Loopable = loopable || loopablePrefixes;
        Required = [.. (required ?? []).DistinctBy(t => t.Id)];
    }

    /// <summary>Fewest techniques.</summary>
    public int MinLength { get; }

    /// <summary>Most techniques.</summary>
    public int MaxLength { get; }

    /// <summary>Whether last-to-first must also be a valid transition.</summary>
    public bool Loopable { get; }

    /// <summary>
    /// Whether every prefix of two or more techniques must also flow from its last technique into the first; used by
    /// progressive expansion, where each prefix is a drill the coach repeats. Implies <see cref="Loopable"/>.
    /// </summary>
    public bool LoopablePrefixes { get; }

    /// <summary>Techniques that must appear.</summary>
    public ImmutableArray<TechniqueDefinition> Required { get; }

    /// <summary>Request with the default skill/objective length range.</summary>
    public static CombinationRequest Default(GenerationOptions options, bool loopable, IEnumerable<TechniqueDefinition>? required = null)
    {
        var (min, max) = CombinationGrammar.LengthRange(options);
        return new CombinationRequest(min, max, loopable, required);
    }
}
