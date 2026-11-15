namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>Target height of a strike, e.g. low, middle or high kick.</summary>
public enum TargetLevel
{
    /// <summary>No target level applies.</summary>
    None = 0,

    /// <summary>Low line (legs).</summary>
    Low = 1,

    /// <summary>Middle line (body).</summary>
    Middle = 2,

    /// <summary>High line (head).</summary>
    High = 3,
}
