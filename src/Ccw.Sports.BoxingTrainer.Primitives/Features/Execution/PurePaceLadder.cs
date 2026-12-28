using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// The pace steps behind the Slower / Faster buttons. A pace is held in hundredths of the normal pace (100 = 1.0×; how fast that is, see
/// <see cref="Domain.Generation.CallTiming.NominalSpeedUp"/>). Each tap adds or takes away 0.2× from the current pace, whatever it is (a workout can start
/// between the whole steps, at the pace the post-workout answers settled on), with no upper end, so Slower undoes Faster exactly. Used by the workout engine.
/// </summary>
public static class PurePaceLadder
{
    /// <summary>The normal pace.</summary>
    public const int NominalPercent = 100;

    /// <summary>The distance between two steps.</summary>
    public const int StepPercent = 20;

    /// <summary>Converts a saved pause to the whole milliseconds used by playback and the settings preview.</summary>
    public static double PauseMilliseconds(double milliseconds, int pacePercent) =>
        Math.Round(milliseconds * NominalPercent / pacePercent, MidpointRounding.AwayFromZero);

    /// <summary>How long a time setting (milliseconds or percent) saved for the normal pace lasts at the given pace: a faster pace makes it shorter.</summary>
    public static int TimeAtPace(int nominalTime, int pacePercent) => (int)PauseMilliseconds(nominalTime, pacePercent);

    /// <summary>The inverse of <see cref="TimeAtPace"/>: the time setting to save for the normal pace so that it lasts as given at this pace.</summary>
    public static int TimeAtNominalPace(int timeAtPace, int pacePercent) =>
        (int)Math.Round((double)timeAtPace * pacePercent / NominalPercent, MidpointRounding.AwayFromZero);

    /// <summary>Moves one step in <paramref name="direction"/>; returns false and the same pace when it cannot go further (it would be slower than the slowest pace).</summary>
    public static bool TryStep(int currentPercent, PaceDirection direction, out int newPercent)
    {
        if (!Enum.IsDefined(direction))
        {
            throw new ArgumentOutOfRangeException(nameof(direction), direction, "Undefined pace direction.");
        }

        if (currentPercent < PaceAdjustment.MinPacePercent)
        {
            throw new ArgumentOutOfRangeException(nameof(currentPercent), currentPercent, "Pace is outside the accepted range.");
        }

        var target = direction == PaceDirection.Faster ? (long)currentPercent + StepPercent : (long)currentPercent - StepPercent;
        var possible = target is >= PaceAdjustment.MinPacePercent and <= int.MaxValue;
        newPercent = possible ? (int)target : currentPercent;
        return possible;
    }
}
