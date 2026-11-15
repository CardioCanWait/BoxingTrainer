namespace Ccw.Sports.BoxingTrainer.Domain.Techniques;

/// <summary>How much recovery time a technique demands, used by the transition grammar to avoid unrealistic chains.</summary>
public enum TechniqueCadence
{
    /// <summary>Light, fast technique that can be thrown again immediately (jab, teep, defences, footwork).</summary>
    Quick = 1,

    /// <summary>Full-rotation or full-weight technique that needs recovery before the same limb is used again.</summary>
    Committed = 2,
}
