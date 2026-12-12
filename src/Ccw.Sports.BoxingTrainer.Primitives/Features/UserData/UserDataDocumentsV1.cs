using System.Text.Json;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;

// Wire DTOs for user-data JSON schema version 1 (preferences, history, favorites). Property names are the contract:
// renaming one is a breaking schema change and requires a new schema version. Durations and timestamps are whole
// milliseconds (timestamps are Unix epoch UTC); enums are the stable camelCase strings of PureUserDataWireNames and
// PureWorkoutPlanWireNames. Absent optional values are omitted; unknown properties are ignored so additive changes stay readable.

internal sealed class UserPreferencesDocumentV1
{
    public int SchemaVersion { get; set; }

    public UserPreferencesDtoV1? Preferences { get; set; }
}

internal sealed class UserPreferencesDtoV1
{
    // The first of the sports; documents written before several sports could be chosen carry only this one.
    public string? Sport { get; set; }

    public List<string?>? Sports { get; set; }

    public string? TemplateSport { get; set; }

    public string? TrainingMode { get; set; }

    public List<string?>? Equipment { get; set; }

    public List<string?>? ExcludedTechniqueIds { get; set; }

    public bool? IncludeWarmUp { get; set; }

    public bool? IncludeCoolDown { get; set; }
}

internal sealed class WorkoutHistoryDocumentV1
{
    public int SchemaVersion { get; set; }

    public List<WorkoutHistoryEntryDtoV1?>? Entries { get; set; }
}

internal sealed class WorkoutHistoryEntryDtoV1
{
    public string? Id { get; set; }

    public long? CompletedAtMs { get; set; }

    public string? Sport { get; set; }

    public string? Objective { get; set; }

    public long? DurationMs { get; set; }

    public string? Status { get; set; }

    public string? WorkoutPlanId { get; set; }

    public int? FinalPacePercent { get; set; }

    public bool IsFinalized { get; set; } = true;

    /// <summary>The full immutable plan snapshot; optional for compatibility with existing history records.</summary>
    public JsonElement? Plan { get; set; }

    public List<PaceAdjustmentDtoV1?>? PaceAdjustments { get; set; }
}

internal sealed class PaceAdjustmentDtoV1
{
    public long? OffsetMs { get; set; }

    public int? PacePercent { get; set; }
}

internal sealed class FavoriteWorkoutsDocumentV1
{
    public int SchemaVersion { get; set; }

    public List<FavoriteWorkoutDtoV1?>? Favorites { get; set; }
}

internal sealed class FavoriteWorkoutDtoV1
{
    public string? Id { get; set; }

    public long? SavedAtMs { get; set; }

    public string? Name { get; set; }

    /// <summary>The complete workout-plan document as written by <c>PureWorkoutPlanJson</c> (it carries its own schema version); kept opaque so a plan of a newer schema version is reported as unsupported rather than as malformed.</summary>
    public JsonElement? Plan { get; set; }
}
