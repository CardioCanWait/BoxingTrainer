namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;

/// <summary>
/// What the timer-style picker offers: one wheel of whole numbers (rounds) or two wheels, minutes and seconds (durations). <see cref="Secondary"/> is empty for a one-wheel picker.
/// </summary>
/// <param name="Primary">The values of the first wheel: the numbers, or the minutes.</param>
/// <param name="Secondary">The values of the seconds wheel, or empty.</param>
/// <param name="Min">The smallest value the picker may return (seconds for durations).</param>
/// <param name="Max">The largest value the picker may return.</param>
/// <param name="Step">The grid the returned value is snapped to.</param>
/// <param name="IsDuration">Whether the value is a duration in seconds shown as minutes and seconds.</param>
public sealed record WheelPickerSpec(IReadOnlyList<int> Primary, IReadOnlyList<int> Secondary, int Min, int Max, int Step, bool IsDuration);

/// <summary>
/// Deterministic logic of the timer-style picker on the customize screen: which values each wheel shows, which wheel positions a current value corresponds to, and which value two
/// wheel positions make, snapped to the same grid as the sliders (<see cref="PureCustomWorkoutRequest.Snap"/>) so a combination such as 0:00 can never be returned.
/// </summary>
public static class PureWheelPicker
{
    private const int SecondsPerMinute = 60;

    /// <summary>A one-wheel picker for whole numbers from <paramref name="min"/> to <paramref name="max"/>.</summary>
    public static WheelPickerSpec ForCount(int min, int max)
    {
        if (min > max)
        {
            throw new ArgumentOutOfRangeException(nameof(min), min, "The minimum must not exceed the maximum.");
        }

        return new WheelPickerSpec([.. Enumerable.Range(min, max - min + 1)], [], min, max, 1, false);
    }

    /// <summary>A minutes-and-seconds picker for durations between the two limits (in seconds); the seconds wheel moves in <paramref name="stepSeconds"/>.</summary>
    public static WheelPickerSpec ForDuration(int minSeconds, int maxSeconds, int stepSeconds)
    {
        if (stepSeconds <= 0 || SecondsPerMinute % stepSeconds != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stepSeconds), stepSeconds, "The step must be positive and divide a minute.");
        }

        if (minSeconds > maxSeconds)
        {
            throw new ArgumentOutOfRangeException(nameof(minSeconds), minSeconds, "The minimum must not exceed the maximum.");
        }

        var minutes = Enumerable.Range(0, (maxSeconds / SecondsPerMinute) + 1);
        var seconds = Enumerable.Range(0, SecondsPerMinute / stepSeconds).Select(i => i * stepSeconds);
        return new WheelPickerSpec([.. minutes], [.. seconds], minSeconds, maxSeconds, stepSeconds, true);
    }

    /// <summary>The wheel positions that show <paramref name="value"/> (first snapped onto the grid); the second index is 0 for a one-wheel picker.</summary>
    public static (int Primary, int Secondary) IndexesOf(WheelPickerSpec spec, int value)
    {
        ArgumentNullException.ThrowIfNull(spec);
        var snapped = PureCustomWorkoutRequest.Snap(value, spec.Min, spec.Max, spec.Step);
        return spec.IsDuration
            ? (snapped / SecondsPerMinute, snapped % SecondsPerMinute / spec.Step)
            : (snapped - spec.Min, 0);
    }

    /// <summary>The value the two wheel positions make, clamped into the allowed range and snapped to the grid.</summary>
    public static int Compose(WheelPickerSpec spec, int primaryIndex, int secondaryIndex)
    {
        ArgumentNullException.ThrowIfNull(spec);
        var primary = spec.Primary[Math.Clamp(primaryIndex, 0, spec.Primary.Count - 1)];
        if (!spec.IsDuration)
        {
            return primary;
        }

        var seconds = spec.Secondary[Math.Clamp(secondaryIndex, 0, spec.Secondary.Count - 1)];
        return PureCustomWorkoutRequest.Snap((primary * SecondsPerMinute) + seconds, spec.Min, spec.Max, spec.Step);
    }
}
