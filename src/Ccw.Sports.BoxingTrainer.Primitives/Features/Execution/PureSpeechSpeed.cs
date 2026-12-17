using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// How much faster than recorded the workout commands (called moves and timed drill commands) are spoken. Up to the normal pace it is always the same, so Slower
/// only lengthens the silences; each Faster step adds a little, up to a limit that still sounds natural. Commands are meant to be spoken fast; the current
/// recordings are not, so the players speed them up and keep the pitch. Set <see cref="AtNormalPace"/> back to 1 for recordings that are already spoken fast.
/// The user's voice-speed setting (<see cref="PureVoiceSpeed"/>) multiplies the result, up to <see cref="FastestWithVoiceSpeed"/>. Other cues use that setting minus ten percentage points, with a 100% minimum. Used by the workout engine, which asks the audio scheduler for the matching speed.
/// </summary>
public static class PureSpeechSpeed
{
    /// <summary>The playback speed of commands at the normal pace and every slower one; 1 is as recorded.</summary>
    public const double AtNormalPace = 1.3;

    /// <summary>The fastest commands are ever played.</summary>
    public const double Fastest = 1.6;

    /// <summary>The fastest commands are ever played once the user's voice speed is applied.</summary>
    public const double FastestWithVoiceSpeed = 2.0;

    /// <summary>The percentage-point slowdown applied to non-command cues.</summary>
    public const int OtherCueSlowdownPoints = 10;

    /// <summary>The speed of non-command speech at the minimum voice setting.</summary>
    public const double MinimumOtherCueSpeed = 1.0;

    /// <summary>Returns the setting's speed for other cues, ten percentage points below command speed and never below normal playback.</summary>
    public static double OtherCues(int voiceSpeedPercent) =>
        Math.Max(MinimumOtherCueSpeed, (PureVoiceSpeed.NormalizePercent(voiceSpeedPercent) - OtherCueSlowdownPoints) / 100.0);

    private const double AddedPerFasterStep = 0.05;

    /// <summary>The playback speed of commands at the given pace.</summary>
    public static double Commands(int pacePercent)
    {
        var fasterSteps = Math.Max(0, pacePercent - PurePaceLadder.NominalPercent) / (double)PurePaceLadder.StepPercent;
        return Math.Min(Fastest, Math.Round(AtNormalPace + (AddedPerFasterStep * fasterSteps), 3));
    }

    /// <summary>The playback speed of commands at the given pace and the user's voice speed (<see cref="PureVoiceSpeed"/> percent; 100 changes nothing).</summary>
    public static double Commands(int pacePercent, int voiceSpeedPercent) =>
        Math.Min(FastestWithVoiceSpeed, Math.Round(Commands(pacePercent) * PureVoiceSpeed.NormalizePercent(voiceSpeedPercent) / 100.0, 3));
}
