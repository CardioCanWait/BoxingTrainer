namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>
/// How the coach voices techniques: by name ("jab", "cross", "hook") or, for the six standard punches, by the boxing
/// punch numbers (1 jab, 2 cross, 3 lead hook, 4 rear hook, 5 lead uppercut, 6 rear uppercut). In both styles every
/// technique without a standard number is spoken by name. Chosen by the user; consumed by the spoken-technique resolver.
/// </summary>
public enum TechniqueCueStyle
{
    /// <summary>Techniques are spoken by name (the default).</summary>
    Names = 0,

    /// <summary>The six standard punches are spoken as the numbers 1 to 6; all other techniques stay named.</summary>
    Numbers = 1,
}
