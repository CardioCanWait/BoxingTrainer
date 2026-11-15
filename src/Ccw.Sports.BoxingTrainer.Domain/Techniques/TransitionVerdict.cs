namespace Ccw.Sports.BoxingTrainer.Domain.Techniques;

/// <summary>Outcome of evaluating one technique-to-technique transition: valid, or the first rule it violates.</summary>
/// <param name="Violation">The violated rule, or null when the transition is valid.</param>
public readonly record struct TransitionVerdict(TransitionRule? Violation)
{
    /// <summary>Whether the transition is biomechanically valid.</summary>
    public bool IsValid => Violation is null;

    /// <summary>A valid verdict.</summary>
    public static TransitionVerdict Valid => new(null);

    /// <summary>A rejected verdict for the given rule.</summary>
    public static TransitionVerdict Invalid(TransitionRule rule) => new(rule);
}
