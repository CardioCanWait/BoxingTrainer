namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>
/// Stance-relative limb a technique uses. Absolute left/right is deliberately absent so one plan serves both
/// orthodox and southpaw practitioners.
/// </summary>
public enum StanceLimb
{
    /// <summary>The technique does not depend on a particular limb (e.g. a conditioning exercise).</summary>
    None = 0,

    /// <summary>Hand nearest the opponent.</summary>
    LeadHand = 1,

    /// <summary>Hand furthest from the opponent.</summary>
    RearHand = 2,

    /// <summary>Leg nearest the opponent.</summary>
    LeadLeg = 3,

    /// <summary>Leg furthest from the opponent.</summary>
    RearLeg = 4,
}
