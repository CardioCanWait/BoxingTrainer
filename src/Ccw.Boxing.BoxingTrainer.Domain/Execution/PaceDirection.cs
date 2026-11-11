namespace Ccw.Boxing.BoxingTrainer.Domain.Execution;

/// <summary>The two live pace buttons of an active workout.</summary>
public enum PaceDirection
{
    /// <summary>Longer gaps between commands.</summary>
    Slower = 1,

    /// <summary>Shorter gaps between commands.</summary>
    Faster = 2,
}
