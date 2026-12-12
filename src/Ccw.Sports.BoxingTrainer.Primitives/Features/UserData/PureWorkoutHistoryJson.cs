using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;

/// <summary>
/// Versioned JSON contract for the workout history (a list of <see cref="WorkoutHistoryEntry"/>). Same versioning rules as
/// <see cref="PureUserPreferencesJson"/>: <c>schemaVersion</c> is read first and dispatches to a per-version reader; unknown versions fail with
/// <see cref="UserDataStoreException"/>. Entry order is preserved exactly as given.
/// </summary>
public static class PureWorkoutHistoryJson
{
    /// <summary>The schema version written by <see cref="Serialize"/>.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>Serializes <paramref name="entries"/> as a schema-version-1 JSON document.</summary>
    public static string Serialize(IReadOnlyList<WorkoutHistoryEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var document = new WorkoutHistoryDocumentV1
        {
            SchemaVersion = CurrentSchemaVersion,
            Entries = [.. entries.Select(ToDto)],
        };

        return JsonSerializer.Serialize(document, UserDataJsonContext.Default.WorkoutHistoryDocumentV1);
    }

    /// <summary>Reads the history from JSON of any supported schema version.</summary>
    /// <exception cref="UserDataStoreException">The text is malformed, has no or an unsupported schema version, or violates the domain invariants.</exception>
    public static IReadOnlyList<WorkoutHistoryEntry> Deserialize(string json) =>
        PureUserDataJsonReader.Read(json, version => version switch
        {
            1 => FromV1(JsonSerializer.Deserialize(json, UserDataJsonContext.Default.WorkoutHistoryDocumentV1)
                ?? throw new UserDataStoreException(UserDataStoreError.Malformed, "The document is empty.")),
            _ => throw PureUserDataJsonReader.UnsupportedVersion(version, CurrentSchemaVersion),
        });

    private static WorkoutHistoryEntryDtoV1 ToDto(WorkoutHistoryEntry entry) => new()
    {
        Id = entry.Id,
        CompletedAtMs = entry.CompletedAt.ToUnixTimeMilliseconds(),
        Sport = PureWorkoutPlanWireNames.ToWire(entry.Sport),
        Objective = PureWorkoutPlanWireNames.ToWire(entry.Objective),
        DurationMs = PureUserDataJsonReader.ToMs(entry.Duration),
        Status = PureUserDataWireNames.ToWire(entry.Status),
        WorkoutPlanId = entry.WorkoutPlanId,
        FinalPacePercent = entry.FinalPacePercent,
        IsFinalized = entry.IsFinalized,
        Plan = ToPlanElement(entry),
        PaceAdjustments = [.. entry.PaceAdjustments.Select(a => new PaceAdjustmentDtoV1 { OffsetMs = PureUserDataJsonReader.ToMs(a.Offset), PacePercent = a.PacePercent })],
    };

    private static List<WorkoutHistoryEntry> FromV1(WorkoutHistoryDocumentV1 document) =>
        PureUserDataJsonReader.Items(document.Entries, "entries").Select(FromDto).ToList();

    private static JsonElement? ToPlanElement(WorkoutHistoryEntry entry)
    {
        if (entry.Plan is not null)
        {
            return PureWorkoutPlanJson.ToElement(entry.Plan);
        }

        if (entry.UnreadablePlanJson is null)
        {
            return null;
        }

        using var document = JsonDocument.Parse(entry.UnreadablePlanJson);
        return document.RootElement.Clone();
    }

    private static WorkoutHistoryEntry FromDto(WorkoutHistoryEntryDtoV1 e)
    {
        var sport = PureWorkoutPlanWireNames.ParseSport(e.Sport);
        var objective = PureWorkoutPlanWireNames.ParseObjective(e.Objective, "entry.objective");
        var plan = TryReadPlan(e.Plan, sport, objective);
        return new WorkoutHistoryEntry(
            id: e.Id ?? throw PureUserDataJsonReader.Missing("entry.id"),
            completedAt: PureUserDataJsonReader.ToTimestamp(e.CompletedAtMs, "entry.completedAtMs"),
            sport: sport,
            objective: objective,
            duration: PureUserDataJsonReader.ToDuration(e.DurationMs, "entry.durationMs"),
            status: PureUserDataWireNames.ParseStatus(e.Status),
            paceAdjustments: PureUserDataJsonReader.Items(e.PaceAdjustments, "entry.paceAdjustments").Select(FromDto).ToList(),
            workoutPlanId: e.WorkoutPlanId,
            finalPacePercent: e.FinalPacePercent,
            plan: plan,
            unreadablePlanJson: e.Plan is { } rawPlan && plan is null ? rawPlan.GetRawText() : null,
            isFinalized: e.IsFinalized);
    }

    private static WorkoutPlan? TryReadPlan(JsonElement? element, CombatSport sport, WorkoutObjective objective)
    {
        if (element is null)
        {
            return null;
        }

        try
        {
            var plan = PureWorkoutPlanJson.FromElement(element.Value);
            return plan.Sport == sport && plan.Objective == objective ? plan : null;
        }
        catch (WorkoutPlanJsonException)
        {
            // A snapshot is an optional history attachment. Preserve the session metadata if a later plan schema or taxonomy cannot read it.
            return null;
        }
    }

    private static PaceAdjustment FromDto(PaceAdjustmentDtoV1 a) => new(
        PureUserDataJsonReader.ToDuration(a.OffsetMs, "paceAdjustment.offsetMs"),
        a.PacePercent ?? throw PureUserDataJsonReader.Missing("paceAdjustment.pacePercent"));
}
