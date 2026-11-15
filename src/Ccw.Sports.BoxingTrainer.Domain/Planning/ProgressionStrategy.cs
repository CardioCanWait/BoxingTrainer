namespace Ccw.Sports.BoxingTrainer.Domain.Planning;

/// <summary>
/// How <c>WorkoutPlanner</c> relates the rounds of one workout to each other: either every round stands on its own
/// with a separate focus, or the rounds form one deliberately designed technical progression.
/// </summary>
public enum ProgressionStrategy
{
    /// <summary>Each round has its own objective and technique pool (for example straight punches, then kicks, then defence, then conditioning).</summary>
    IndependentFocusRounds = 1,

    /// <summary>Techniques are introduced stage by stage, reinforced and combined in later rounds, with rising execution demands and a short finisher.</summary>
    TechnicalProgression = 2,
}
