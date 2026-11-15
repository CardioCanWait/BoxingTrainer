namespace Ccw.Sports.BoxingTrainer.Domain.Workouts;

/// <summary>Internal invariant checks shared by the workout-plan types; all failures raise <see cref="DomainValidationException"/>.</summary>
internal static class Guard
{
    public static string NotBlank(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainValidationException($"{name} must not be blank.");
        }

        return value;
    }

    public static T Defined<T>(T value, string name) where T : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new DomainValidationException($"{name} has an undefined value '{value}'.");
        }

        return value;
    }

    private static void WholeMilliseconds(TimeSpan value, string name)
    {
        if (value.Ticks % TimeSpan.TicksPerMillisecond != 0)
        {
            throw new DomainValidationException($"{name} must be a whole number of milliseconds.");
        }
    }

    public static TimeSpan Positive(TimeSpan value, string name)
    {
        if (value <= TimeSpan.Zero)
        {
            throw new DomainValidationException($"{name} must be greater than zero.");
        }

        if (value > MaxDuration)
        {
            throw new DomainValidationException($"{name} must not exceed {MaxDuration}.");
        }

        WholeMilliseconds(value, name);

        return value;
    }

    /// <summary>Upper bound for any single duration; keeps sums of durations representable.</summary>
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(24);

    public static TimeSpan NotNegative(TimeSpan value, string name)
    {
        if (value < TimeSpan.Zero)
        {
            throw new DomainValidationException($"{name} must not be negative.");
        }

        if (value > MaxDuration)
        {
            throw new DomainValidationException($"{name} must not exceed {MaxDuration}.");
        }

        WholeMilliseconds(value, name);

        return value;
    }

    public static int InRange(int value, int min, int max, string name)
    {
        if (value < min || value > max)
        {
            throw new DomainValidationException($"{name} must be between {min} and {max} but was {value}.");
        }

        return value;
    }

    /// <summary>Normalises a timestamp to UTC and truncates it to whole milliseconds so it survives the millisecond-based wire format unchanged.</summary>
    public static DateTimeOffset UtcMilliseconds(DateTimeOffset value) =>
        DateTimeOffset.FromUnixTimeMilliseconds(value.ToUnixTimeMilliseconds());
}
