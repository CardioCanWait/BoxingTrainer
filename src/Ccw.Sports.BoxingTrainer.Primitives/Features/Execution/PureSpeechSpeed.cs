namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// How much faster than recorded the workout commands (called moves and timed drill commands) are spoken. It does not depend on the pace: Slower and Faster
/// change only the silences. Commands are meant to be spoken fast; the current recordings are not, so the players speed them up and keep the pitch. Set it back
/// to 1 for recordings that are already spoken fast. Used by the workout engine, which asks the audio scheduler for this speed.
/// </summary>
public static class PureSpeechSpeed
{
    /// <summary>The playback speed of commands; 1 is as recorded.</summary>
    public const double Commands = 1.3;
}
