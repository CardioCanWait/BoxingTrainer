using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>Converts the workout pace and fine-tuned timing values into one overall tempo and finds the pace that produces a requested tempo.</summary>
public static class PureWorkoutTempo
{
    /// <summary>The highest workout pace represented by the Settings tempo slider.</summary>
    public const int MaximumSliderPacePercent = 1000;
    private const int RepresentativeCommandMilliseconds = 1000;
    private const int RepresentativeStrikes = 3;
    private static double DefaultCycleMilliseconds => CallPause.DefaultBaseMilliseconds
        + (CallPause.DefaultPerStrikeMilliseconds * (RepresentativeStrikes - 1))
        + (RepresentativeCommandMilliseconds / PureSpeechSpeed.Commands(PurePaceLadder.NominalPercent, PureVoiceSpeed.DefaultPercent))
        + PureCommandSpacing.DefaultMilliseconds;

    /// <summary>Returns the overall tempo as a percent of the default cycle, using a three-strike call and one spoken command as the reference.</summary>
    public static int CalculatePercent(int pacePercent, int basePauseMilliseconds, int perStrikeMilliseconds, int commandSpacingMilliseconds, int voiceSpeedPercent)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pacePercent, PaceAdjustment.MinPacePercent);
        var callPause = Math.Min(CallPause.Longest.TotalMilliseconds,
            PurePaceLadder.PauseMilliseconds(basePauseMilliseconds + ((double)perStrikeMilliseconds * (RepresentativeStrikes - 1)), pacePercent));
        var commandGap = PurePaceLadder.PauseMilliseconds(commandSpacingMilliseconds, pacePercent);
        var speech = RepresentativeCommandMilliseconds / PureSpeechSpeed.Commands(pacePercent, voiceSpeedPercent);
        var cycle = callPause + commandGap + speech;
        return (int)Math.Round(100 * DefaultCycleMilliseconds / cycle, MidpointRounding.AwayFromZero);
    }

    /// <summary>Finds the workout pace whose displayed overall tempo is nearest the requested percentage.</summary>
    public static int FindPacePercent(int targetTempoPercent, int basePauseMilliseconds, int perStrikeMilliseconds, int commandSpacingMilliseconds, int voiceSpeedPercent)
    {
        var minimum = PaceAdjustment.MinPacePercent;
        var maximum = MaximumSliderPacePercent;
        if (targetTempoPercent <= CalculatePercent(minimum, basePauseMilliseconds, perStrikeMilliseconds, commandSpacingMilliseconds, voiceSpeedPercent))
        {
            return minimum;
        }

        if (targetTempoPercent >= CalculatePercent(maximum, basePauseMilliseconds, perStrikeMilliseconds, commandSpacingMilliseconds, voiceSpeedPercent))
        {
            return maximum;
        }

        while (minimum < maximum)
        {
            var middle = minimum + ((maximum - minimum) / 2);
            if (CalculatePercent(middle, basePauseMilliseconds, perStrikeMilliseconds, commandSpacingMilliseconds, voiceSpeedPercent) < targetTempoPercent)
            {
                minimum = middle + 1;
            }
            else
            {
                maximum = middle;
            }
        }

        return minimum;
    }
}
