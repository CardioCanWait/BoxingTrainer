using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>Calculates the overall coach tempo from the same four-strike reference cycle that the workout engine schedules.</summary>
public static class PureWorkoutTempo
{
    /// <summary>Returns the slowest tempo reachable with these fine-tuning values.</summary>
    public static int MinimumReachablePercent(int performanceMultiplierPercent, int commandSpacingMilliseconds, int voiceSpeedPercent) =>
        CalculatePercent(PaceAdjustment.MinPacePercent, performanceMultiplierPercent, commandSpacingMilliseconds, voiceSpeedPercent);

    /// <summary>Returns the fastest tempo reachable with these fine-tuning values.</summary>
    public static int MaximumReachablePercent(int performanceMultiplierPercent, int commandSpacingMilliseconds, int voiceSpeedPercent) =>
        CalculatePercent(MaximumSliderPacePercent, performanceMultiplierPercent, commandSpacingMilliseconds, voiceSpeedPercent);

    /// <summary>The highest workout pace searched when translating a tempo value to the workout pace.</summary>
    public const int MaximumSliderPacePercent = 1000;

    private static readonly TimeSpan DefaultCycle = CalculateCycle(
        PurePaceLadder.NominalPercent,
        PerformanceTimeMultiplier.DefaultPercent,
        PureCommandSpacing.DefaultMilliseconds,
        PureVoiceSpeed.DefaultPercent);

    /// <summary>Returns the overall tempo as a percent of the default four-strike call, its announcement gaps and its performance interval.</summary>
    public static int CalculatePercent(int pacePercent, int performanceMultiplierPercent, int commandSpacingMilliseconds, int voiceSpeedPercent)
    {
        var cycle = CalculateCycle(pacePercent, performanceMultiplierPercent, commandSpacingMilliseconds, voiceSpeedPercent);
        return (int)Math.Round(100 * DefaultCycle.TotalMilliseconds / cycle.TotalMilliseconds, MidpointRounding.AwayFromZero);
    }

    /// <summary>Finds the workout pace whose displayed overall tempo is nearest the requested percentage.</summary>
    public static int FindPacePercent(int targetTempoPercent, int performanceMultiplierPercent, int commandSpacingMilliseconds, int voiceSpeedPercent)
    {
        var minimum = PaceAdjustment.MinPacePercent;
        var maximum = MaximumSliderPacePercent;
        var target = Math.Clamp(targetTempoPercent,
            MinimumReachablePercent(performanceMultiplierPercent, commandSpacingMilliseconds, voiceSpeedPercent),
            MaximumReachablePercent(performanceMultiplierPercent, commandSpacingMilliseconds, voiceSpeedPercent));
        while (minimum < maximum)
        {
            var middle = minimum + ((maximum - minimum) / 2);
            if (CalculatePercent(middle, performanceMultiplierPercent, commandSpacingMilliseconds, voiceSpeedPercent) < target)
            {
                minimum = middle + 1;
            }
            else
            {
                maximum = middle;
            }
        }

        var faster = Math.Max(PaceAdjustment.MinPacePercent, minimum - 1);
        return Math.Abs(CalculatePercent(faster, performanceMultiplierPercent, commandSpacingMilliseconds, voiceSpeedPercent) - target)
            < Math.Abs(CalculatePercent(minimum, performanceMultiplierPercent, commandSpacingMilliseconds, voiceSpeedPercent) - target)
            ? faster
            : minimum;
    }

    private static TimeSpan CalculateCycle(int pacePercent, int performanceMultiplierPercent, int commandSpacingMilliseconds, int voiceSpeedPercent)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pacePercent, PaceAdjustment.MinPacePercent);
        ArgumentOutOfRangeException.ThrowIfLessThan(performanceMultiplierPercent, PerformanceTimeMultiplier.MinimumPercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(performanceMultiplierPercent, PerformanceTimeMultiplier.MaximumPercent);
        ArgumentOutOfRangeException.ThrowIfNegative(commandSpacingMilliseconds);

        var performance = PureCommandSchedule.CombinationPerformWait(PureVoiceSample.Techniques, SkillLevel.Intermediate,
            performanceMultiplierPercent, pacePercent);
        var spacing = TimeSpan.FromMilliseconds(PurePaceLadder.PauseMilliseconds(commandSpacingMilliseconds * 3d, pacePercent));
        var speech = TimeSpan.FromMilliseconds(CallTiming.PlannedSpeech(PureVoiceSample.Techniques.Count).TotalMilliseconds
            / PureSpeechSpeed.Commands(pacePercent, voiceSpeedPercent));
        return performance + spacing + speech;
    }
}
