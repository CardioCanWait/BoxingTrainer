namespace Ccw.Sports.BoxingTrainer.Domain.Techniques;

/// <summary>
/// Whether executing a technique alters the practitioner's relative stance. Temporary effects (a switch kick) return
/// to the original stance by the end of the technique; explicit changes (a stance switch) flip lead and rear for
/// every following technique in the sequence.
/// </summary>
public enum StanceEffect
{
    /// <summary>The stance is unchanged.</summary>
    None = 0,

    /// <summary>The legs swap only for the duration of the technique; the stance is the same afterwards.</summary>
    Temporary = 1,

    /// <summary>The practitioner ends in the opposite relative stance: lead and rear are exchanged.</summary>
    Changes = 2,
}
