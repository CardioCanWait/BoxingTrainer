namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>The app-settings keys of the warm-up.</summary>
public static class WarmUpSettingsKeys
{
    /// <summary>How many workouts were finished or stopped, which decides the next warm-up.</summary>
    public const string Draw = "warmup_draw";

    /// <summary>Whether the coach explains how the workout works during the warm-up.</summary>
    public const string Explanation = "coach.warmup-explanation";
}
