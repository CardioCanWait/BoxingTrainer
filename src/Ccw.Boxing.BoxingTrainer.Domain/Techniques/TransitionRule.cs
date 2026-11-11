namespace Ccw.Boxing.BoxingTrainer.Domain.Techniques;

/// <summary>The biomechanical rule a rejected technique-to-technique transition violates (see <see cref="TransitionRules"/>).</summary>
public enum TransitionRule
{
    /// <summary>Conditioning exercises only chain with other conditioning exercises, never with strikes, defences or footwork.</summary>
    ConditioningIsolation = 1,

    /// <summary>The technique may not directly follow itself.</summary>
    NotRepeatable = 2,

    /// <summary>A committed technique cannot be followed by another committed technique with the same limb (no recovery).</summary>
    CommittedSameLimb = 3,

    /// <summary>After a committed rear-leg technique the weight is forward, so a lead-leg technique needs footwork in between.</summary>
    RearToLeadLeg = 4,

    /// <summary>A kick, knee or elbow cannot directly connect with a strike two range steps away (long to close or the reverse).</summary>
    RangeSkip = 5,
}
