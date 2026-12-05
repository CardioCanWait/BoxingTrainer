using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// The pace steps behind the Slower / Faster buttons. A pace is held in hundredths of the normal pace (100 = 1.0×; how fast that is, see
/// <see cref="Domain.Generation.CallTiming.NominalSpeedUp"/>). The steps are 0.2× apart (0.2×, 0.4× … 1.0×, 1.2× …) with no upper end, so Slower undoes
/// Faster exactly. A pace that is not on a step (for example restored from older data) moves to the nearest step in the requested direction. Used by the
/// workout engine.
/// </summary>
public static class PurePaceLadder
{
    /// <summary>The normal pace.</summary>
    public const int NominalPercent = 100;

    /// <summary>The distance between two steps.</summary>
    public const int StepPercent = 20;

    /// <summary>Moves one step in <paramref name="direction"/>; returns false and the same pace when it cannot go further (slower than the lowest step).</summary>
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

        var target = direction == PaceDirection.Faster
            ? ((currentPercent / StepPercent) + 1L) * StepPercent
            : (currentPercent - 1L) / StepPercent * StepPercent;
        var possible = target is >= StepPercent and <= int.MaxValue;
        newPercent = possible ? (int)target : currentPercent;
        return possible;
    }
}
