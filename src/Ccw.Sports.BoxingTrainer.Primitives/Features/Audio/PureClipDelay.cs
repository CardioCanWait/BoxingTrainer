namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// How much longer than its recorded length a voice recording takes to play on this device (the player has to prepare, start and release it). The audio
/// scheduler measures one sample per recording that plays to its end and adds the typical value to its speech length estimates, so the workout engine only
/// starts speech that really fits before its deadline. It differs between phones and audio outputs, which is why it is measured and not fixed. Pure and
/// deterministic.
/// </summary>
public static class PureClipDelay
{
    /// <summary>How many measurements are needed before they replace <see cref="Assumed"/>.</summary>
    public const int MinimumSamples = 3;

    /// <summary>How many of the latest measurements are kept, so the value follows a change of audio output.</summary>
    public const int Window = 20;

    /// <summary>The delay taken for granted until enough recordings have been measured.</summary>
    public static readonly TimeSpan Assumed = TimeSpan.FromMilliseconds(350);

    /// <summary>The largest delay one measurement can report; anything longer is a stall, not the way the device plays.</summary>
    public static readonly TimeSpan Largest = TimeSpan.FromMilliseconds(1500);

    /// <summary>One measurement: the time the player <paramref name="taken"/> beyond the <paramref name="recorded"/> length, from zero to <see cref="Largest"/>.</summary>
    public static TimeSpan Sample(TimeSpan taken, TimeSpan recorded)
    {
        var extra = taken - recorded;
        return extra < TimeSpan.Zero ? TimeSpan.Zero : extra > Largest ? Largest : extra;
    }

    /// <summary>The median of <paramref name="samples"/>, or <see cref="Assumed"/> while there are fewer than <see cref="MinimumSamples"/>.</summary>
    public static TimeSpan Typical(IReadOnlyCollection<TimeSpan> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (samples.Count < MinimumSamples)
        {
            return Assumed;
        }

        var ordered = samples.Order().ToArray();
        var middle = ordered.Length / 2;
        return ordered.Length % 2 == 1 ? ordered[middle] : (ordered[middle - 1] + ordered[middle]) / 2;
    }
}
