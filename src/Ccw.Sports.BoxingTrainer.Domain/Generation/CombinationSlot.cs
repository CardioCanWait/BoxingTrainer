using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// The kind of technique a position of a <see cref="CombinationPattern"/> accepts. Patterns talk about slot kinds rather
/// than concrete techniques, which is what keeps generation grammar-driven instead of catalogue-driven.
/// </summary>
public enum CombinationSlot
{
    /// <summary>A punch.</summary>
    Punch = 1,

    /// <summary>Any strike: punch, kick, knee or elbow.</summary>
    Strike = 2,

    /// <summary>A kick or knee.</summary>
    LegStrike = 3,

    /// <summary>An elbow.</summary>
    Elbow = 4,

    /// <summary>A slip, block or other defence.</summary>
    Defense = 5,

    /// <summary>A footwork cue.</summary>
    Footwork = 6,

    /// <summary>Any technique except conditioning (used by the generator's unrestricted fallback search).</summary>
    Any = 7,
}

/// <summary>Matching between slot kinds and technique definitions.</summary>
public static class CombinationSlots
{
    /// <summary>Whether <paramref name="technique"/> may fill a slot of kind <paramref name="slot"/>.</summary>
    public static bool Accepts(this CombinationSlot slot, TechniqueDefinition technique)
    {
        ArgumentNullException.ThrowIfNull(technique);
        return slot switch
        {
            CombinationSlot.Punch => technique.Category == TechniqueCategory.Punch,
            CombinationSlot.Strike => technique.IsStrike,
            CombinationSlot.LegStrike => technique.Category is TechniqueCategory.Kick or TechniqueCategory.Knee,
            CombinationSlot.Elbow => technique.Category == TechniqueCategory.Elbow,
            CombinationSlot.Defense => technique.Category == TechniqueCategory.Defense,
            CombinationSlot.Footwork => technique.Category == TechniqueCategory.Footwork,
            CombinationSlot.Any => technique.Category != TechniqueCategory.Conditioning,
            _ => false,
        };
    }
}
