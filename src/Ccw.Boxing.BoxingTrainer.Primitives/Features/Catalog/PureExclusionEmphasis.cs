using Ccw.Boxing.BoxingTrainer.Domain.Generation;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Catalog;

/// <summary>Builds the planner's emphasis profile that excludes a set of technique ids, shared by templates, recommendations and customization.</summary>
public static class PureExclusionEmphasis
{
    /// <summary>Returns an emphasis profile marking every given technique as excluded (the default profile when the list is empty).</summary>
    public static EmphasisProfile For(IEnumerable<string> excludedTechniqueIds)
    {
        ArgumentNullException.ThrowIfNull(excludedTechniqueIds);
        return EmphasisProfile.Create(excludedTechniqueIds.Select(id => new KeyValuePair<string, TechniqueEmphasis>(id, TechniqueEmphasis.Excluded)));
    }
}
