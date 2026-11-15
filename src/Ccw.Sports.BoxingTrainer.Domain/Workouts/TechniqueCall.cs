namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>
/// One announced movement in a drill: a stable technique key (e.g. "jab", "rear-low-kick"), its category, the
/// stance-relative limb and the target level. Immutable; used inside <see cref="DrillPlan"/> sequences. The key is
/// the link to the (future) technique catalogue and to prerecorded voice clips; this type holds no sport rules.
/// </summary>
public sealed record TechniqueCall
{
    /// <summary>Creates a validated technique call.</summary>
    public TechniqueCall(string techniqueId, TechniqueCategory category, StanceLimb limb = StanceLimb.None, TargetLevel targetLevel = TargetLevel.None)
    {
        TechniqueId = Guard.NotBlank(techniqueId, nameof(techniqueId));
        Category = Guard.Defined(category, nameof(category));
        Limb = Guard.Defined(limb, nameof(limb));
        TargetLevel = Guard.Defined(targetLevel, nameof(targetLevel));
    }

    /// <summary>Stable technique key.</summary>
    public string TechniqueId { get; }

    /// <summary>Technique family.</summary>
    public TechniqueCategory Category { get; }

    /// <summary>Stance-relative limb.</summary>
    public StanceLimb Limb { get; }

    /// <summary>Target height, or <see cref="TargetLevel.None"/>.</summary>
    public TargetLevel TargetLevel { get; }
}
