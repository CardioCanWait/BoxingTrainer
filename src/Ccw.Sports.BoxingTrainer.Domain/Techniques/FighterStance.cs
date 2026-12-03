namespace Ccw.Sports.BoxingTrainer.Domain.Techniques;

/// <summary>
/// The stance the user trains in. Plans and technique ids stay stance-relative (lead and rear); the user's stance only
/// decides which side is called "left" and which "right" in speech and text.
/// </summary>
public enum FighterStance
{
    /// <summary>Left foot forward: the lead side is the left, the rear side the right. The default.</summary>
    Orthodox = 0,

    /// <summary>Right foot forward: the lead side is the right, the rear side the left.</summary>
    Southpaw = 1,
}
