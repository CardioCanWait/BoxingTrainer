using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

/// <summary>
/// Defines the saved voice-speed range and snaps user values to its supported steps. The value is a percentage of the usual speed of spoken workout commands:
/// 110 is the default. Larger values speed commands up further; see <c>PureSpeechSpeed</c>.
/// </summary>
public static class PureVoiceSpeed
{
    /// <summary>The slowest speed the setting allows.</summary>
    public const int MinimumPercent = 100;

    /// <summary>The speed used for users who have not changed the setting.</summary>
    public const int DefaultPercent = 110;

    /// <summary>The fastest speed offered by the training settings slider.</summary>
    public const int MaximumPercent = 135;

    /// <summary>The interval between available slider values.</summary>
    public const int StepPercent = 5;

    /// <summary>Returns a value in range, rounded to the closest supported slider step.</summary>
    public static int NormalizePercent(int percent)
    {
        return PureCustomWorkoutRequest.Snap(percent, MinimumPercent, MaximumPercent, StepPercent);
    }
}
