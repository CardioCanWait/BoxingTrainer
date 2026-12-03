using System.Collections.Immutable;

namespace Ccw.Sports.BoxingTrainer.Domain.Techniques;

/// <summary>
/// One part of a warm-up, such as mobility: how many of its exercises a warm-up takes and which it takes them from, in the order they run. The groups are listed in
/// <see cref="DefaultTechniqueVocabulary.WarmUpGroups"/> and read by the warm-up planner.
/// </summary>
/// <param name="Picks">Exercises a warm-up takes from the group.</param>
/// <param name="TechniqueIds">The exercises of the group.</param>
public sealed record WarmUpGroup(int Picks, ImmutableArray<string> TechniqueIds);
