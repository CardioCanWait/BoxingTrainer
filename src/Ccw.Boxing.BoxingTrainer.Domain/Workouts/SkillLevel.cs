namespace Ccw.Boxing.BoxingTrainer.Domain.Workouts;

/// <summary>Training level that sets the initial complexity, pace and demands of a workout.</summary>
public enum SkillLevel
{
    /// <summary>Simple combinations, controlled pace, fewer transitions.</summary>
    Beginner = 1,

    /// <summary>Longer combinations, defensive movements, greater variation.</summary>
    Intermediate = 2,

    /// <summary>Complex combinations, transitions, faster pacing.</summary>
    Advanced = 3,
}
