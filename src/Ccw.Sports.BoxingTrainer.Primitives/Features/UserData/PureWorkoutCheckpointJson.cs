using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;

/// <summary>
/// Versioned JSON contract for the single workout checkpoint slot (<see cref="WorkoutCheckpoint"/>). Same rules as
/// <see cref="PureUserPreferencesJson"/>: <c>schemaVersion</c> is read first and dispatches to a per-version reader, and unknown versions
/// fail with <see cref="UserDataStoreException"/>. The empty slot (nothing to recover) is a document without a checkpoint; it deserializes to null.
/// </summary>
public static class PureWorkoutCheckpointJson
{
    /// <summary>The schema version written by <see cref="Serialize"/>.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>The document that represents an empty slot.</summary>
    public static string SerializeEmpty() =>
        JsonSerializer.Serialize(new WorkoutCheckpointDocumentV1 { SchemaVersion = CurrentSchemaVersion }, UserDataJsonContext.Default.WorkoutCheckpointDocumentV1);

    /// <summary>Serializes <paramref name="checkpoint"/> as a schema-version-1 JSON document.</summary>
    public static string Serialize(WorkoutCheckpoint checkpoint)
    {
        ArgumentNullException.ThrowIfNull(checkpoint);
        var document = new WorkoutCheckpointDocumentV1
        {
            SchemaVersion = CurrentSchemaVersion,
            Checkpoint = new WorkoutCheckpointDtoV1
            {
                WorkoutPlanId = checkpoint.WorkoutPlanId,
                HistoryEntryId = checkpoint.HistoryEntryId,
                SavedAtMs = checkpoint.SavedAt.ToUnixTimeMilliseconds(),
                BlockIndex = checkpoint.BlockIndex,
                State = ToWire(checkpoint.State),
                IsPaused = checkpoint.IsPaused,
                ElapsedInSegmentMs = PureUserDataJsonReader.ToMs(checkpoint.ElapsedInSegment),
                DrillIndex = checkpoint.DrillIndex,
                ElapsedInDrillMs = PureUserDataJsonReader.ToMs(checkpoint.ElapsedInDrill),
                TrainingElapsedMs = PureUserDataJsonReader.ToMs(checkpoint.TrainingElapsed),
                PacePercent = checkpoint.PacePercent,
                PaceAdjustments = [.. checkpoint.PaceAdjustments.Select(a => new PaceAdjustmentDtoV1 { OffsetMs = PureUserDataJsonReader.ToMs(a.Offset), PacePercent = a.PacePercent })],
            },
        };

        return JsonSerializer.Serialize(document, UserDataJsonContext.Default.WorkoutCheckpointDocumentV1);
    }

    /// <summary>Reads the slot from JSON of any supported schema version; null when the slot is empty.</summary>
    /// <exception cref="UserDataStoreException">The text is malformed, has no or an unsupported schema version, or violates the domain invariants.</exception>
    public static WorkoutCheckpoint? Deserialize(string json) =>
        PureUserDataJsonReader.Read(json, version => version switch
        {
            1 => FromV1(JsonSerializer.Deserialize(json, UserDataJsonContext.Default.WorkoutCheckpointDocumentV1)
                ?? throw new UserDataStoreException(UserDataStoreError.Malformed, "The document is empty.")),
            _ => throw PureUserDataJsonReader.UnsupportedVersion(version, CurrentSchemaVersion),
        });

    private static WorkoutCheckpoint? FromV1(WorkoutCheckpointDocumentV1 document)
    {
        var c = document.Checkpoint;
        if (c is null)
        {
            return null;
        }

        try
        {
            return new WorkoutCheckpoint(
                c.WorkoutPlanId ?? throw PureUserDataJsonReader.Missing("checkpoint.workoutPlanId"),
                PureUserDataJsonReader.ToTimestamp(c.SavedAtMs, "checkpoint.savedAtMs"),
                c.BlockIndex ?? throw PureUserDataJsonReader.Missing("checkpoint.blockIndex"),
                ParseState(c.State),
                c.IsPaused ?? throw PureUserDataJsonReader.Missing("checkpoint.isPaused"),
                PureUserDataJsonReader.ToDuration(c.ElapsedInSegmentMs, "checkpoint.elapsedInSegmentMs"),
                c.DrillIndex ?? throw PureUserDataJsonReader.Missing("checkpoint.drillIndex"),
                PureUserDataJsonReader.ToDuration(c.ElapsedInDrillMs, "checkpoint.elapsedInDrillMs"),
                PureUserDataJsonReader.ToDuration(c.TrainingElapsedMs, "checkpoint.trainingElapsedMs"),
                c.PacePercent ?? throw PureUserDataJsonReader.Missing("checkpoint.pacePercent"),
                PureUserDataJsonReader.Items(c.PaceAdjustments, "checkpoint.paceAdjustments")
                    .Select(a => new PaceAdjustment(PureUserDataJsonReader.ToDuration(a.OffsetMs, "paceAdjustment.offsetMs"), a.PacePercent ?? throw PureUserDataJsonReader.Missing("paceAdjustment.pacePercent")))
                    .ToList(),
                c.HistoryEntryId);
        }
        catch (DomainValidationException ex)
        {
            throw new UserDataStoreException(UserDataStoreError.InvalidContent, ex.Message, ex);
        }
    }

    private static string ToWire(WorkoutExecutionState state) => state switch
    {
        WorkoutExecutionState.Preparing => "preparing",
        WorkoutExecutionState.Active => "active",
        WorkoutExecutionState.Resting => "resting",
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Only running states are stored."),
    };

    private static WorkoutExecutionState ParseState(string? wire) => wire switch
    {
        "preparing" => WorkoutExecutionState.Preparing,
        "active" => WorkoutExecutionState.Active,
        "resting" => WorkoutExecutionState.Resting,
        null => throw PureUserDataJsonReader.Missing("checkpoint.state"),
        _ => throw new UserDataStoreException(UserDataStoreError.InvalidContent, $"Unknown checkpoint state '{wire}'."),
    };
}
