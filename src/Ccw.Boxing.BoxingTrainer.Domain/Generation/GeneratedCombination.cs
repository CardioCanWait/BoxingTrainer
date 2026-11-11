using System.Collections.Immutable;
using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Generation;

/// <summary>A generated technique sequence together with the pattern it came from (<c>fallback-walk</c> when no pattern fitted).</summary>
/// <param name="PatternName">Name of the instantiated <see cref="CombinationPattern"/>.</param>
/// <param name="Techniques">The ordered techniques (never empty).</param>
public sealed record GeneratedCombination(string PatternName, ImmutableArray<TechniqueDefinition> Techniques)
{
    /// <summary>Ids in order.</summary>
    public IEnumerable<string> Ids => Techniques.Select(t => t.Id);

    /// <summary>The announcement calls for a <see cref="DrillPlan"/>.</summary>
    public ImmutableArray<TechniqueCall> ToCalls() => [.. Techniques.Select(t => t.ToCall())];
}
