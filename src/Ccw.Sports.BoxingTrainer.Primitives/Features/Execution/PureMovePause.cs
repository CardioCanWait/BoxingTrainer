using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>Accounts for silence already present in recordings and audio-player handover when determining any required wait between cues.</summary>
public static class PureMovePause
{
    /// <summary>From the end of one recording to the start of a prepared next one with nothing waited (measured on an Android phone).</summary>
    public static readonly TimeSpan PlayerHandOver = TimeSpan.FromMilliseconds(60);

    /// <summary>How long to wait between the recording <paramref name="before"/> and the one <paramref name="after"/> so <paramref name="heard"/> silence is heard.</summary>
    public static TimeSpan Wait(TimeSpan heard, AudioFragmentTiming before, AudioFragmentTiming after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        var wait = heard - before.TrailingSilence - after.LeadingSilence - PlayerHandOver;
        return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
    }
}
