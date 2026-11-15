namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>Structure of a generated round.</summary>
public enum RoundStyle
{
    /// <summary>Chosen from the objective: intervals for explosive and high-intensity objectives, drills otherwise.</summary>
    Auto = 0,

    /// <summary>A sequence of coach-paced, self-paced and progressive-expansion drills.</summary>
    Drills = 1,

    /// <summary>A work/rest interval block (<see cref="IntensityIntervalGenerator"/>).</summary>
    Intervals = 2,
}
