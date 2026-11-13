namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Customization;

/// <summary>Technique families a user may switch off for one workout on the customization screen (for example no kicks because of a knee).</summary>
public enum RestrictableCategory
{
    /// <summary>Kicks.</summary>
    Kicks = 1,

    /// <summary>Knee strikes.</summary>
    Knees = 2,

    /// <summary>Elbow strikes.</summary>
    Elbows = 3,

    /// <summary>Defensive moves (slips, blocks and similar).</summary>
    Defense = 4,
}
