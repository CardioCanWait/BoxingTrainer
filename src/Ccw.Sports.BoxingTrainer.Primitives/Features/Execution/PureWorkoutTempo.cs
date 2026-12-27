using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>Calculates the overall coach tempo from the same four-strike reference cycle that the workout engine schedules.</summary>
public static class PureWorkoutTempo
{
    /// <summary>The minimum tempo represented by the Settings slider, in percent of normal.</summary>
    public const int MinimumSliderTempoPercent = 10;

    /// <summary>The maximum tempo represented by the Settings slider, in percent of normal.</summary>
    public const int MaximumSliderTempoPercent = 500;

    /// <summary>The highest workout pace searched when translating a tempo value to the workout pace.</summary>
    public const int MaximumSliderPacePercent = 1000;

    private static readonly IReadOnlyList<TechniqueDefinition> ReferenceCombination =
    [
        TechniqueCatalog.Default.Get("jab"),
        TechniqueCatalog.Default.Get("cross"),
        TechniqueCatalog.Default.Get("lead-hook"),
        TechniqueCatalog.Default.Get("rear-low-kick"),
    ];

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
        var target = Math.Clamp(targetTempoPercent, MinimumSliderTempoPercent, MaximumSliderTempoPercent);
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

        return minimum;
    }

    private static TimeSpan CalculateCycle(int pacePercent, int performanceMultiplierPercent, int commandSpacingMilliseconds, int voiceSpeedPercent)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pacePercent, PaceAdjustment.MinPacePercent);
        ArgumentOutOfRangeException.ThrowIfLessThan(performanceMultiplierPercent, PerformanceTimeMultiplier.MinimumPercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(performanceMultiplierPercent, PerformanceTimeMultiplier.MaximumPercent);
        ArgumentOutOfRangeException.ThrowIfNegative(commandSpacingMilliseconds);

        var performance = PureCommandSchedule.CombinationPerformWait(ReferenceCombination, SkillLevel.Intermediate,
            performanceMultiplierPercent, pacePercent);
        var spacing = TimeSpan.FromMilliseconds(PurePaceLadder.PauseMilliseconds(commandSpacingMilliseconds * 3d, pacePercent));
        var speech = TimeSpan.FromMilliseconds(CallTiming.PlannedSpeech(ReferenceCombination.Count).TotalMilliseconds
            / PureSpeechSpeed.Commands(pacePercent, voiceSpeedPercent));
        return performance + spacing + speech;
    }
}
