namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>Closed set of Instruction phrases in the semantic audio vocabulary; each value maps to exactly one fragment key in the Primitives vocabulary module.</summary>
public enum AudioInstructionCue
{
    /// <summary>Spoken as "Hands up!".</summary>
    KeepGuardUp = 1,

    /// <summary>Spoken as "Reset your stance".</summary>
    ResetStance = 2,

    /// <summary>Spoken as "Switch stance".</summary>
    SwitchStance = 3,

    /// <summary>Spoken as "Combine".</summary>
    Combine = 4,

    /// <summary>Spoken as "Breathe".</summary>
    Breathe = 5,

    /// <summary>Spoken as "Keep moving".</summary>
    MoveAround = 6,
}
