using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;

/// <summary>
/// Shared reading skeleton of the user-data serializers: reads <c>schemaVersion</c> first, hands the version to the document-specific
/// dispatcher, and translates every low-level failure (malformed JSON, domain invariant violations, embedded workout-plan errors) into the
/// single <see cref="UserDataStoreException"/>, so a stored file can never surface a raw parser exception.
/// </summary>
internal static class PureUserDataJsonReader
{
    /// <summary>Largest duration the domain accepts (24 hours) in milliseconds; rejects values whose conversion to a TimeSpan could overflow.</summary>
    private const long MaxDurationMs = 24L * 60 * 60 * 1000;

    /// <summary>Reads <paramref name="json"/> through <paramref name="readVersion"/>, which receives the document's schema version and must throw <see cref="UnsupportedVersion"/> for versions it does not know.</summary>
    public static T Read<T>(string json, Func<int, T> readVersion)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            var probe = JsonSerializer.Deserialize(json, UserDataJsonContext.Default.SchemaVersionProbe)
                ?? throw new UserDataStoreException(UserDataStoreError.Malformed, "The document is empty.");
            var version = probe.SchemaVersion
                ?? throw new UserDataStoreException(UserDataStoreError.MissingSchemaVersion, "The document has no 'schemaVersion'.");
            return readVersion(version);
        }
        catch (JsonException ex)
        {
            throw new UserDataStoreException(UserDataStoreError.Malformed, $"The document is not valid JSON of the expected shape: {ex.Message}", ex);
        }
        catch (DomainValidationException ex)
        {
            throw new UserDataStoreException(UserDataStoreError.InvalidContent, ex.Message, ex);
        }
        catch (WorkoutPlanJsonException ex)
        {
            var error = ex.Error == WorkoutPlanJsonError.UnsupportedSchemaVersion
                ? UserDataStoreError.UnsupportedSchemaVersion
                : UserDataStoreError.InvalidContent;
            throw new UserDataStoreException(error, ex.Message, ex);
        }
    }

    /// <summary>Creates the failure for a schema version the reader does not know.</summary>
    public static UserDataStoreException UnsupportedVersion(int version, int supported) =>
        new(UserDataStoreError.UnsupportedSchemaVersion, $"Schema version {version} is not supported (supported: {supported}).");

    /// <summary>Creates the failure for a missing required field.</summary>
    public static UserDataStoreException Missing(string field) =>
        new(UserDataStoreError.InvalidContent, $"'{field}' is required.");

    /// <summary>Returns the non-null items of a required wire list; null items are invalid content.</summary>
    public static IEnumerable<TItem> Items<TItem>(IEnumerable<TItem?>? list, string field) where TItem : class =>
        (list ?? throw Missing(field)).Select(item => item ?? throw new UserDataStoreException(UserDataStoreError.InvalidContent, $"'{field}' must not contain null items."));

    /// <summary>Converts a wire millisecond count to a timestamp.</summary>
    public static DateTimeOffset ToTimestamp(long? ms, string field)
    {
        var value = ms ?? throw Missing(field);
        try
        {
            return DateTimeOffset.FromUnixTimeMilliseconds(value);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            throw new UserDataStoreException(UserDataStoreError.InvalidContent, $"'{field}' is out of range.", ex);
        }
    }

    /// <summary>Converts a wire millisecond count to a duration; range limits are enforced by the domain constructors.</summary>
    public static TimeSpan ToDuration(long? ms, string field)
    {
        var value = ms ?? throw Missing(field);
        if (value < 0 || value > MaxDurationMs)
        {
            throw new UserDataStoreException(UserDataStoreError.InvalidContent, $"'{field}' is out of range.");
        }

        return TimeSpan.FromMilliseconds(value);
    }

    /// <summary>Converts a duration to whole wire milliseconds.</summary>
    public static long ToMs(TimeSpan value) => value.Ticks / TimeSpan.TicksPerMillisecond;
}
