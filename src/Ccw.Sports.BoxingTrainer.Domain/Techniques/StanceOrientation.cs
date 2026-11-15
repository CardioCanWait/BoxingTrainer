namespace Ccw.Sports.BoxingTrainer.Domain.Techniques;

/// <summary>
/// The practitioner's relative stance within a sequence, compared with where the sequence started. Lead and rear
/// always refer to the current stance, so orientation only records whether an explicit stance change has flipped it.
/// </summary>
public enum StanceOrientation
{
    /// <summary>Same stance as at the start of the sequence.</summary>
    Original = 0,

    /// <summary>Lead and rear exchanged by an odd number of explicit stance changes.</summary>
    Switched = 1,
}
