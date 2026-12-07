namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Home;

/// <summary>Identifies which existing catalog can open a Home workout proposal.</summary>
public enum HomeWorkoutProposalSource
{
    /// <summary>A workout from the user's synchronized curated catalog.</summary>
    Curated,

    /// <summary>A workout generated from a built-in template.</summary>
    Template,
}
