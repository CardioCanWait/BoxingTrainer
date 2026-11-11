using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.UserData;

/// <summary>
/// One change of the command pace the user made during a session: at <see cref="Offset"/> into the session the pace became
/// <see cref="PacePercent"/> percent of the plan's nominal pace (100 = as planned, below 100 = slower). The history keeps these so the
/// recommendation logic can see whether a workout felt too fast or too slow.
/// </summary>
public sealed record PaceAdjustment
{
    /// <summary>Lowest accepted pace, as percent of nominal.</summary>
    public const int MinPacePercent = 25;

    /// <summary>Highest accepted pace, as percent of nominal.</summary>
    public const int MaxPacePercent = 400;

    /// <summary>Creates an adjustment; throws <see cref="DomainValidationException"/> for a negative or too large offset or a pace outside the accepted range.</summary>
    public PaceAdjustment(TimeSpan offset, int pacePercent)
    {
        Offset = Guard.NotNegative(offset, nameof(offset));
        PacePercent = Guard.InRange(pacePercent, MinPacePercent, MaxPacePercent, nameof(pacePercent));
    }

    /// <summary>Time since the session started at which the pace changed (whole milliseconds).</summary>
    public TimeSpan Offset { get; }

    /// <summary>The new pace as percent of the plan's nominal pace.</summary>
    public int PacePercent { get; }
}
