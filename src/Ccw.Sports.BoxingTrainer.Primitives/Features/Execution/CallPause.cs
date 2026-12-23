using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// The user's choice of how long the coach stays silent after calling a combination at the normal pace: a base pause plus an extra pause for every strike
/// after the first. Loaded and saved by the call pause service of the application and turned into a wait, with <see cref="Wait"/>, by the workout engine.
/// Also defines the range and steps of the two settings. Immutable.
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

    /// <summary>The longest silence after a call, however slow the pace.</summary>
    public static readonly TimeSpan Longest = TimeSpan.FromSeconds(6);

    /// <summary>A base pause in range, rounded to the closest supported step.</summary>
    public static int NormalizeBaseMilliseconds(int milliseconds) =>
        PureCustomWorkoutRequest.Snap(milliseconds, MinimumBaseMilliseconds, MaximumBaseMilliseconds, BaseStepMilliseconds);

    /// <summary>An extra pause per strike in range, rounded to the closest supported step.</summary>
    public static int NormalizePerStrikeMilliseconds(int milliseconds) =>
        PureCustomWorkoutRequest.Snap(milliseconds, MinimumPerStrikeMilliseconds, MaximumPerStrikeMilliseconds, PerStrikeStepMilliseconds);

    /// <summary>
    /// The silence after a call, scaled by the user's pace like every other pause and never longer than <see cref="Longest"/>. A call of the power focus
    /// keeps at least its planned time to perform.
    /// </summary>
    /// <param name="strikes">How many moves were called.</param>
    /// <param name="plannedPerform">The planned time to perform, a reference timing.</param>
    /// <param name="pacePercent">The current pace; 100 is normal and larger is faster.</param>
    /// <param name="focus">The focus of the drill.</param>
    public TimeSpan Wait(int strikes, TimeSpan plannedPerform, int pacePercent, WorkoutObjective focus)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(strikes, 1);
        var nominal = BaseMilliseconds + ((double)PerExtraStrikeMilliseconds * (strikes - 1));
        var wait = TimeSpan.FromMilliseconds(Math.Round(nominal * PurePaceLadder.NominalPercent / pacePercent, MidpointRounding.AwayFromZero));
        if (focus == WorkoutObjective.SpeedAndPower)
        {
            var planned = PureCommandSchedule.ScaledInterval(plannedPerform, pacePercent);
            wait = planned > wait ? planned : wait;
        }

        return wait < Longest ? wait : Longest;
    }
}
