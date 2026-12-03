using Ccw.Sports.BoxingTrainer.Domain.Techniques;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Techniques;

/// <summary>
/// Converts the stored stance text to and from <see cref="FighterStance"/> and says on which side of the body a lead or
/// rear technique is. Anything that is not exactly a known stored value means <see cref="FighterStance.Orthodox"/>.
/// Used by the stance setting, by the spoken clips and by the written technique names.
/// </summary>
public static class PureFighterStance
{
    /// <summary>Stored text of <see cref="FighterStance.Orthodox"/>.</summary>
    public const string OrthodoxValue = "orthodox";

    /// <summary>Stored text of <see cref="FighterStance.Southpaw"/>.</summary>
    public const string SouthpawValue = "southpaw";

    /// <summary>The stance for a stored value; <see cref="FighterStance.Orthodox"/> for anything unrecognized.</summary>
    public static FighterStance Parse(string? stored) =>
        string.Equals(stored, SouthpawValue, StringComparison.Ordinal) ? FighterStance.Southpaw : FighterStance.Orthodox;

    /// <summary>The text to store for <paramref name="stance"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The stance is not a defined value.</exception>
    public static string ToStoredValue(FighterStance stance) => stance switch
    {
        FighterStance.Orthodox => OrthodoxValue,
        FighterStance.Southpaw => SouthpawValue,
        _ => throw new ArgumentOutOfRangeException(nameof(stance), stance, "Unknown stance."),
    };

    /// <summary>Whether a technique of the lead (<paramref name="isLead"/>) or rear side is done with the left side of the body.</summary>
    /// <param name="isLead">True for the lead side, false for the rear side, relative to the stance the user is in at that moment.</param>
    /// <param name="stance">The user's own stance.</param>
    /// <param name="orientation">Whether an earlier stance switch of the same sequence exchanged lead and rear.</param>
    public static bool IsLeft(bool isLead, FighterStance stance, StanceOrientation orientation = StanceOrientation.Original) =>
        isLead ^ (stance == FighterStance.Southpaw) ^ (orientation == StanceOrientation.Switched);

    /// <summary>
    /// For each technique of one combination, in order, whether the lead side is the left side at that moment. A technique whose
    /// <see cref="StanceEffect"/> is <see cref="StanceEffect.Changes"/> exchanges the sides for the techniques after it. The written
    /// counterpart of the tracking <see cref="Audio.PureSpokenTechniques"/> does for the spoken clips.
    /// </summary>
    /// <param name="techniqueIds">The technique ids of one combination, in order.</param>
    /// <param name="stance">The user's own stance.</param>
    /// <param name="catalog">Source of each technique's stance effect; ids missing from it have no effect.</param>
    public static IReadOnlyList<bool> LeadIsLeft(IReadOnlyList<string> techniqueIds, FighterStance stance, TechniqueCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(techniqueIds);
        ArgumentNullException.ThrowIfNull(catalog);

        var sides = new bool[techniqueIds.Count];
        var orientation = StanceOrientation.Original;
        for (var i = 0; i < sides.Length; i++)
        {
            sides[i] = IsLeft(true, stance, orientation);
            if (catalog.TryGet(techniqueIds[i], out var definition) && definition.StanceEffect == StanceEffect.Changes)
            {
                orientation = orientation == StanceOrientation.Original ? StanceOrientation.Switched : StanceOrientation.Original;
            }
        }

        return sides;
    }
}
