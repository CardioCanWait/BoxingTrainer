using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>Defines the fine-tuning range for time allowed to perform a called combination.</summary>
public static class PerformanceTimeMultiplier
{
    /// <summary>The shortest allowed performance interval, as a percent of the strike-based estimate.</summary>
    public const int MinimumPercent = 25;

    /// <summary>The default performance interval, as a percent of the strike-based estimate.</summary>
    public const int DefaultPercent = 100;

    /// <summary>The longest allowed performance interval, as a percent of the strike-based estimate.</summary>
    public const int MaximumPercent = 200;

    /// <summary>The distance between available slider values.</summary>
    public const int StepPercent = 5;

    /// <summary>Returns a value in range, rounded to the closest supported slider step.</summary>
    public static int NormalizePercent(int percent) =>
        PureCustomWorkoutRequest.Snap(percent, MinimumPercent, MaximumPercent, StepPercent);
}
