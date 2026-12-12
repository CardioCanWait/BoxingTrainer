namespace Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;

// Wire DTOs for the workout-checkpoint JSON schema version 1. Same conventions as UserDataDocumentsV1: property names are the contract,
// durations are whole milliseconds, timestamps are Unix epoch UTC milliseconds, an absent optional value is omitted. A document without a
// "checkpoint" object is the empty slot (what clearing writes).

internal sealed class WorkoutCheckpointDocumentV1
{
    public int SchemaVersion { get; set; }

    public WorkoutCheckpointDtoV1? Checkpoint { get; set; }
}

internal sealed class WorkoutCheckpointDtoV1
{
    public string? WorkoutPlanId { get; set; }

    public string? HistoryEntryId { get; set; }

    public long? SavedAtMs { get; set; }

    public int? BlockIndex { get; set; }

    public string? State { get; set; }

    public bool? IsPaused { get; set; }

    public long? ElapsedInSegmentMs { get; set; }

    public int? DrillIndex { get; set; }

    public long? ElapsedInDrillMs { get; set; }

    public long? TrainingElapsedMs { get; set; }

    public int? PacePercent { get; set; }

    public List<PaceAdjustmentDtoV1?>? PaceAdjustments { get; set; }
}
