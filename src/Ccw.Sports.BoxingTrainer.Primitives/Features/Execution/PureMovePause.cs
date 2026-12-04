using Ccw.Sports.BoxingTrainer.Domain.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// The silence between the moves of a called combination. What the athlete hears is the planned pause of the drill plus what the player and the recordings add at
/// the nominal pace, all scaled by the pace, so every Slower or Faster step changes the whole pause by the same ratio. The audio scheduler waits only for the part
/// that is not there anyway: the recordings hold trailing and leading silence, and even a prepared player takes a moment to start. Used by the workout engine and the audio scheduler. Pure and deterministic.
/// </summary>
public static class PureMovePause
{
    /// <summary>
    /// Silence heard on top of the planned pause at the nominal pace before pauses followed the pace (measured on an Android phone: starting a player and the
    /// edges of two recordings). Keeping it in the scaled amount leaves 100 percent sounding as it did.
    /// </summary>
    public static readonly TimeSpan AddedAtNominalPace = TimeSpan.FromMilliseconds(240);

    /// <summary>From the end of one recording to the start of a prepared next one with nothing waited (measured on an Android phone).</summary>
    public static readonly TimeSpan PlayerHandOver = TimeSpan.FromMilliseconds(60);

    /// <summary>The silence to be heard between two moves; none for a drill that plans none.</summary>
    public static TimeSpan Heard(TimeSpan plannedPause, int pacePercent) => plannedPause == TimeSpan.Zero
        ? TimeSpan.Zero
        : PureCommandSchedule.ScaledInterval(plannedPause + AddedAtNominalPace, pacePercent);

    /// <summary>How long to wait between the recording <paramref name="before"/> and the one <paramref name="after"/> so <paramref name="heard"/> silence is heard.</summary>
    public static TimeSpan Wait(TimeSpan heard, AudioFragmentTiming before, AudioFragmentTiming after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        var wait = heard - before.TrailingSilence - after.LeadingSilence - PlayerHandOver;
        return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
    }
}
