using Ccw.Boxing.BoxingTrainer.Domain.Execution;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// The discrete pace steps behind the Slower / Faster buttons. Pace is a percentage of the planned command speed
/// (100 = as planned, 50 = half speed so gaps are twice as long; 25 to 400 spans the whole range accepted by <see cref="PaceAdjustment"/>). Each press moves one step along a fixed ladder, never
/// beyond its ends, and a pace that is not on the ladder (for example restored from older data) moves to the nearest step
/// in the requested direction. All values stay inside the range accepted by <see cref="PaceAdjustment"/>.
/// </summary>
public static class PurePaceLadder
{
    /// <summary>The nominal pace, i.e. the plan as written.</summary>
    public const int NominalPercent = 100;

    private static readonly int[] Steps = [25, 35, 50, 65, 80, 100, 125, 150, 200, 300, 400];

    /// <summary>All ladder steps, ascending.</summary>
    public static IReadOnlyList<int> AllSteps() => Steps;

    /// <summary>Moves one step in <paramref name="direction"/>; returns false and the same pace when already at that end of the ladder.</summary>
    public static bool TryStep(int currentPercent, PaceDirection direction, out int newPercent)
    {
        if (!Enum.IsDefined(direction))
        {
            throw new ArgumentOutOfRangeException(nameof(direction), direction, "Undefined pace direction.");
        }

        if (currentPercent is < PaceAdjustment.MinPacePercent or > PaceAdjustment.MaxPacePercent)
        {
            throw new ArgumentOutOfRangeException(nameof(currentPercent), currentPercent, "Pace is outside the accepted range.");
        }

        int? target = direction == PaceDirection.Faster
            ? Steps.Where(s => s > currentPercent).Select(s => (int?)s).FirstOrDefault()
            : Steps.Where(s => s < currentPercent).Select(s => (int?)s).LastOrDefault();
        newPercent = target ?? currentPercent;
        return target is not null;
    }
}
