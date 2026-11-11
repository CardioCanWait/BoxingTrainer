namespace Ccw.Boxing.BoxingTrainer.Domain.Workouts;

/// <summary>
/// A workout published by the curated catalog (BoxingTrainer-Data) together with the content version it was cached at.
/// Curated workouts are authored content: they are fixed, so automatic personalization (level adaptation, regeneration,
/// reshuffling of techniques or timings) must not alter them — <see cref="AllowsPersonalization"/> is the single flag adapters of
/// the personalization and generation features consult. What the user may still change live during a session is the pacing
/// (speed of commands and rest), which is a playback concern applied on top of the unchanged plan: <see cref="SupportsRuntimePacing"/>.
/// Immutable; produced by the curated catalog use cases after the workout passed validation.
/// </summary>
public sealed record CuratedWorkout
{
    /// <summary>Creates a curated workout.</summary>
    /// <param name="plan">The validated, unchanged plan as published.</param>
    /// <param name="version">Content version from the catalog, at least 1.</param>
    public CuratedWorkout(WorkoutPlan plan, int version)
    {
        Plan = plan ?? throw new DomainValidationException("plan is required.");
        Version = version >= 1 ? version : throw new DomainValidationException("version must be at least 1.");
    }

    /// <summary>The plan exactly as published.</summary>
    public WorkoutPlan Plan { get; }

    /// <summary>Catalog content version.</summary>
    public int Version { get; }

    /// <summary>Always false: curated workouts are immune to automatic personalization.</summary>
    public bool AllowsPersonalization => false;

    /// <summary>Always true: the player may apply live pacing controls without changing the plan.</summary>
    public bool SupportsRuntimePacing => true;
}
