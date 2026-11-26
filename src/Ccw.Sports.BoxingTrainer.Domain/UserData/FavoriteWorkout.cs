using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.UserData;

/// <summary>
/// A workout the user saved to repeat later. It stores the complete <see cref="WorkoutPlan"/> as it was, not just the random seed or template
/// it was generated from, so a later change of the generator or rule set does not alter what the user favourited. The one exception: a plan of the old
/// repetitive style is planned again, with the same shape, the first time the favourite is read; the favourite keeps its id, name and saved time. The
/// favourite has its own <see cref="Id"/> (the plan's id identifies the generated workout, not the user's saved copy). Persisted through
/// <c>IFavoriteWorkoutsPort</c>.
/// </summary>
public sealed record FavoriteWorkout
{
    /// <summary>Creates a favourite; throws <see cref="DomainValidationException"/> for a blank id or name, or a null plan.</summary>
    public FavoriteWorkout(string id, DateTimeOffset savedAt, WorkoutPlan plan, string? name = null)
    {
        Id = Guard.NotBlank(id, nameof(id));
        SavedAt = Guard.UtcMilliseconds(savedAt);
        Plan = plan ?? throw new DomainValidationException("plan must not be null.");
        Name = name is null ? null : Guard.NotBlank(name, nameof(name)).Trim();
    }

    /// <summary>Unique id of the favourite.</summary>
    public string Id { get; }

    /// <summary>When the user saved it, in UTC.</summary>
    public DateTimeOffset SavedAt { get; }

    /// <summary>The exact workout.</summary>
    public WorkoutPlan Plan { get; }

    /// <summary>Optional user-chosen name.</summary>
    public string? Name { get; }
}
