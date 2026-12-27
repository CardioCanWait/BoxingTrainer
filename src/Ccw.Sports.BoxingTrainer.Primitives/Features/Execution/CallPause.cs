using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// Legacy base and per-strike pause preferences, retained for compatibility and migration. New workouts use strike timing and the single performance-time multiplier.
/// Also defines the ranges and steps used to read the old stored values. Immutable.
/// </summary>
/// <param name="BaseMilliseconds">The silence after a call of one strike.</param>
/// <param name="PerExtraStrikeMilliseconds">What every strike after the first adds.</param>
public sealed record CallPause(int BaseMilliseconds, int PerExtraStrikeMilliseconds)
{
    /// <summary>The shortest base pause offered.</summary>
    public const int MinimumBaseMilliseconds = 300;

    /// <summary>The longest base pause offered.</summary>
    public const int MaximumBaseMilliseconds = 2500;

    /// <summary>The base pause used until the user chooses one.</summary>
    public const int DefaultBaseMilliseconds = 1000;

    /// <summary>The distance between two base pause values.</summary>
    public const int BaseStepMilliseconds = 100;

    /// <summary>The smallest extra pause per strike offered.</summary>
    public const int MinimumPerStrikeMilliseconds = 0;

    /// <summary>The largest extra pause per strike offered.</summary>
    public const int MaximumPerStrikeMilliseconds = 1000;

    /// <summary>The extra pause per strike used until the user chooses one.</summary>
    public const int DefaultPerStrikeMilliseconds = 300;

    /// <summary>The distance between two values of the extra pause.</summary>
    public const int PerStrikeStepMilliseconds = 50;

    /// <summary>A base pause in range, rounded to the closest supported step.</summary>
    public static int NormalizeBaseMilliseconds(int milliseconds) =>
        PureCustomWorkoutRequest.Snap(milliseconds, MinimumBaseMilliseconds, MaximumBaseMilliseconds, BaseStepMilliseconds);

    /// <summary>An extra pause per strike in range, rounded to the closest supported step.</summary>
    public static int NormalizePerStrikeMilliseconds(int milliseconds) =>
        PureCustomWorkoutRequest.Snap(milliseconds, MinimumPerStrikeMilliseconds, MaximumPerStrikeMilliseconds, PerStrikeStepMilliseconds);

}
