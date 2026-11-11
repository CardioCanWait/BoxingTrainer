namespace Ccw.Boxing.BoxingTrainer.Domain.Workouts;

/// <summary>
/// Thrown when a workout-plan model is constructed with values that violate its invariants. The plan types validate
/// in their constructors so an instance, once created, is always valid; callers such as the JSON deserializer
/// translate this exception into their own error type.
/// </summary>
public sealed class DomainValidationException : Exception
{
    /// <summary>Creates the exception with a description of the violated invariant.</summary>
    public DomainValidationException(string message) : base(message)
    {
    }
}
