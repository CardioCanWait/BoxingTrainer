namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>
/// One of the four training focuses used consistently by workout generation, templates, customization and Home goals.
/// Legacy serialized focus values are translated when workout plans are read.
/// </summary>
public enum WorkoutObjective
{
    /// <summary>Short combinations that finish with a committed power strike.</summary>
    SpeedAndPower = 1,

    /// <summary>Longer rounds at a steady, manageable effort.</summary>
    AerobicConditioning = 2,

    /// <summary>Short, demanding rounds with short recovery periods.</summary>
    HighIntensityIntervalTraining = 3,

    /// <summary>Progressive combinations practised with emphasis on clean technique.</summary>
    Technique = 4,
}
