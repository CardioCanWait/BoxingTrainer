namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// How much faster than recorded the workout commands (called moves and timed drill commands) are spoken. Up to the normal pace it is always the same, so Slower
/// only lengthens the silences; each Faster step adds a little, up to a limit that still sounds natural. Commands are meant to be spoken fast; the current
/// recordings are not, so the players speed them up and keep the pitch. Set <see cref="AtNormalPace"/> back to 1 for recordings that are already spoken fast.
/// Used by the workout engine, which asks the audio scheduler for this speed.
/// </summary>
public static class PureSpeechSpeed
{
    /// <summary>The playback speed of commands at the normal pace and every slower one; 1 is as recorded.</summary>
    public const double AtNormalPace = 1.3;

    /// <summary>The fastest commands are ever played.</summary>
    public const double Fastest = 1.6;

    private const double AddedPerFasterStep = 0.05;

    /// <summary>The playback speed of commands at the given pace.</summary>
    public static double Commands(int pacePercent)
    {
        var fasterSteps = Math.Max(0, pacePercent - PurePaceLadder.NominalPercent) / (double)PurePaceLadder.StepPercent;
        return Math.Min(Fastest, Math.Round(AtNormalPace + (AddedPerFasterStep * fasterSteps), 3));
    }
}
