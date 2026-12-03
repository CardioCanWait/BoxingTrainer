namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>Broad family of a <see cref="TechniqueCall"/>, used for restrictions and progression rules.</summary>
public enum TechniqueCategory
{
    /// <summary>Straight punches, hooks, uppercuts.</summary>
    Punch = 1,

    /// <summary>Kicks including teeps.</summary>
    Kick = 2,

    /// <summary>Knee strikes.</summary>
    Knee = 3,

    /// <summary>Elbow strikes.</summary>
    Elbow = 4,

    /// <summary>Slips, ducks, blocks, parries.</summary>
    Defense = 5,

    /// <summary>Simple movement cues such as stepping back or pivoting.</summary>
    Footwork = 6,

    /// <summary>Optional conditioning exercises such as sprawls, pushups, jumps, burpees.</summary>
    Conditioning = 7,

    /// <summary>Warm-up movements such as jumping jacks and arm circles; never part of a combination.</summary>
    WarmUp = 8,

    /// <summary>Cool-down exercises such as stretches, planks and deep breathing; never part of a combination.</summary>
    CoolDown = 9,
}
