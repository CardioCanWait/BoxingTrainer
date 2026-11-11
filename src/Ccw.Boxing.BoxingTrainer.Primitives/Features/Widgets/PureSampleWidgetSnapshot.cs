using System.Text.Json;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Widgets;

/// <summary>
/// Deterministic rules for <see cref="SampleWidgetSnapshot"/>: advancing the live state on a refresh, and the validated JSON form shared
/// with the native widgets. The widget refresh code (Android updater, iOS host publisher) calls these; nothing here touches storage or the clock.
/// </summary>
public static class PureSampleWidgetSnapshot
{
    /// <summary>The schema version this build writes and accepts.</summary>
    public const int CurrentVersion = 1;

    /// <summary>The state after a refresh at <paramref name="nowUtc"/>: the counter continues from <paramref name="previous"/> (or starts at 1).</summary>
    public static SampleWidgetSnapshot Next(SampleWidgetSnapshot? previous, DateTimeOffset nowUtc)
        => new(CurrentVersion, nowUtc.ToUnixTimeSeconds(), (previous?.RefreshCount ?? 0) + 1);

    /// <summary>The JSON document the native widgets read.</summary>
    public static string Serialize(SampleWidgetSnapshot snapshot) => JsonSerializer.Serialize(snapshot);

    /// <summary>True for a state this build understands: the current schema version, a non-negative observation time and a counter of at least 1.</summary>
    public static bool Validate(SampleWidgetSnapshot snapshot)
        => snapshot is { PayloadVersion: CurrentVersion, ObservationUnixSeconds: >= 0, RefreshCount: >= 1 };

    /// <summary>The revision that orders two states: the observation time in seconds, so a later refresh always supersedes an earlier one.</summary>
    public static long CalculateSourceRevision(SampleWidgetSnapshot snapshot) => snapshot.ObservationUnixSeconds;

    /// <summary>
    /// True when an envelope around <paramref name="snapshot"/> is consistent: the payload is valid, the revision is the one derived from it, and the
    /// timestamps never run backwards (observed, then fetched, then published). Foundation's App Group snapshot store calls it before it accepts a document.
    /// </summary>
    public static bool ValidateEnvelope(SampleWidgetSnapshot snapshot, long sourceRevision, DateTimeOffset fetchedAtUtc, DateTimeOffset publishedAtUtc)
        => Validate(snapshot)
            && sourceRevision == CalculateSourceRevision(snapshot)
            && fetchedAtUtc.ToUnixTimeSeconds() >= snapshot.ObservationUnixSeconds
            && publishedAtUtc >= fetchedAtUtc;

    /// <summary>Reads a stored document; null when it is missing, broken, from a different schema version or out of range.</summary>
    public static SampleWidgetSnapshot? TryDeserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        try
        {
            var snapshot = JsonSerializer.Deserialize<SampleWidgetSnapshot>(json);
            return snapshot is not null && Validate(snapshot) ? snapshot : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
