namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// Defines the saved voice-speed range and snaps user values to its supported steps. The value is a percentage of the usual speed of spoken workout commands:
/// 100 keeps today's playback and larger values speed every command up further (see <c>PureSpeechSpeed</c>, which applies it on top of the pace-based speed).
/// </summary>
public static class PureVoiceSpeed
{
    /// <summary>The usual speed and the default that preserves current playback.</summary>
    public const int MinimumPercent = 100;

    /// <summary>The fastest speed offered by the training settings slider.</summary>
    public const int MaximumPercent = 150;

    /// <summary>The interval between available slider values.</summary>
    public const int StepPercent = 5;

    /// <summary>Returns a value in range, rounded to the closest supported slider step.</summary>
    public static int NormalizePercent(int percent)
    {
        var bounded = Math.Clamp(percent, MinimumPercent, MaximumPercent);
        var steps = (int)Math.Round((bounded - MinimumPercent) / (double)StepPercent, MidpointRounding.AwayFromZero);
        return Math.Clamp(MinimumPercent + (steps * StepPercent), MinimumPercent, MaximumPercent);
    }
}
