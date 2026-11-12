using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Planning;

/// <summary>
/// The hard upper and lower limits a planned workout must respect: round length, number of rounds, warm-up and cooldown length, rest length
/// and total displayed duration (which includes warm-up, rests and cooldown). Used by <c>WorkoutPlanner</c> to reject impossible requests
/// and by the workout validator to flag plans that break the limits. The defaults are conservative product limits for a guided audio workout,
/// not physiological claims.
/// </summary>
public sealed record WorkoutDurationCaps
{
    /// <summary>Smallest accepted warm-up or cooldown cap: each block is split into steps of at least one generated self-paced drill.</summary>
    public static readonly TimeSpan MinWarmUpOrCoolDown = TimeSpan.FromMinutes(1);

    /// <summary>Creates caps; every value must be positive (warm-up and cooldown at least one minute) and the minimum round must not exceed the maximum round.</summary>
    public WorkoutDurationCaps(
        TimeSpan minRound,
        TimeSpan maxRound,
        int maxRounds,
        TimeSpan maxWarmUp,
        TimeSpan maxCoolDown,
        TimeSpan maxRest,
        TimeSpan maxWorkout)
    {
        MinRound = Guard.Positive(minRound, nameof(minRound));
        MaxRound = Guard.Positive(maxRound, nameof(maxRound));
        if (MinRound > MaxRound)
        {
            throw new DomainValidationException("minRound must not exceed maxRound.");
        }

        MaxRounds = Guard.InRange(maxRounds, 1, 100, nameof(maxRounds));
        MaxWarmUp = AtLeast(maxWarmUp, MinWarmUpOrCoolDown, nameof(maxWarmUp));
        MaxCoolDown = AtLeast(maxCoolDown, MinWarmUpOrCoolDown, nameof(maxCoolDown));
        MaxRest = Guard.Positive(maxRest, nameof(maxRest));
        MaxWorkout = Guard.Positive(maxWorkout, nameof(maxWorkout));
        if (MaxWorkout < MinRound)
        {
            throw new DomainValidationException("maxWorkout must be at least minRound.");
        }
    }

    /// <summary>The product defaults: rounds 30 s to 10 min, at most 20 rounds, warm-up and cooldown up to 15 min, rests up to 5 min, workout up to 90 min.</summary>
    public static WorkoutDurationCaps Default { get; } = new(
        TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(10),
        20,
        TimeSpan.FromMinutes(15),
        TimeSpan.FromMinutes(15),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(90));

    private static TimeSpan AtLeast(TimeSpan value, TimeSpan minimum, string name)
    {
        Guard.Positive(value, name);
        return value >= minimum ? value : throw new DomainValidationException($"{name} must be at least {minimum} but was {value}.");
    }

    /// <summary>Shortest allowed training round.</summary>
    public TimeSpan MinRound { get; }

    /// <summary>Longest allowed training round.</summary>
    public TimeSpan MaxRound { get; }

    /// <summary>Largest number of training rounds (warm-up and cooldown excluded).</summary>
    public int MaxRounds { get; }

    /// <summary>Longest allowed warm-up.</summary>
    public TimeSpan MaxWarmUp { get; }

    /// <summary>Longest allowed cooldown.</summary>
    public TimeSpan MaxCoolDown { get; }

    /// <summary>Longest allowed rest after any single block.</summary>
    public TimeSpan MaxRest { get; }

    /// <summary>Longest allowed total duration including warm-up, rests and cooldown.</summary>
    public TimeSpan MaxWorkout { get; }
}
