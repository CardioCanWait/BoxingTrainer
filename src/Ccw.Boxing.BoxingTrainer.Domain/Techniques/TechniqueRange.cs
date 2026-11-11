namespace Ccw.Boxing.BoxingTrainer.Domain.Techniques;

/// <summary>
/// Distance from the opponent at which a technique is thrown. Ordered from furthest to closest so the transition
/// grammar can measure how many range steps a combination has to close or open.
/// </summary>
public enum TechniqueRange
{
    /// <summary>Full extension: jab, cross, kicks and teeps.</summary>
    Long = 1,

    /// <summary>Mid distance: hooks and other bent-arm punches; also the neutral range of defences and footwork.</summary>
    Mid = 2,

    /// <summary>Inside distance: uppercuts, knees and elbows.</summary>
    Close = 3,
}
