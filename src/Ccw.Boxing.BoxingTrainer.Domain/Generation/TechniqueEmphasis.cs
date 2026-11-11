namespace Ccw.Boxing.BoxingTrainer.Domain.Generation;

/// <summary>
/// How strongly the user wants one technique represented in generated drills, from 0 to 4. The level scales the
/// technique's selection weight in <see cref="EmphasisProfile"/>; level 0 removes it from generation entirely and
/// level 4 additionally obliges the round generator to include it at least once in every generated round.
/// </summary>
public enum TechniqueEmphasis
{
    /// <summary>Never generated.</summary>
    Excluded = 0,

    /// <summary>Generated less often than normal.</summary>
    Reduced = 1,

    /// <summary>The catalogue's baseline frequency (default).</summary>
    Normal = 2,

    /// <summary>Generated noticeably more often.</summary>
    Boosted = 3,

    /// <summary>Boosted, and mandatory: every generated round contains it at least once.</summary>
    Mandatory = 4,
}
