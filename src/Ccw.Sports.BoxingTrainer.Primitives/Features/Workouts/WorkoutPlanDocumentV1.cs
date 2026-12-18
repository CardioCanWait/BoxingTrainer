namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

// Wire DTOs for workout-plan JSON schema version 1. Property names are the contract: renaming one is a
// breaking schema change and requires a new schema version. Durations are whole milliseconds; enums are
// stable camelCase strings (see PureWorkoutPlanWireNames), independent of C# member names. Absent optional
// values are omitted. Unknown properties are ignored so additive changes stay readable.

internal sealed class WorkoutPlanDocumentV1
{
    public int? SchemaVersion { get; set; }

    public WorkoutDtoV1? Workout { get; set; }
}

internal sealed class WorkoutDtoV1
{
    public string? Id { get; set; }

    public string? Sport { get; set; }

    public string? RulesetId { get; set; }

    public string? Objective { get; set; }

    public string? SkillLevel { get; set; }

    public string? TrainingMode { get; set; }

    public int? Intensity { get; set; }

    public string? TemplateId { get; set; }

    public string? GeneratorVersion { get; set; }

    public string? RuleSetVersion { get; set; }

    public int? RandomSeed { get; set; }

    public DateTimeOffset? GeneratedAtUtc { get; set; }

    public RoundDtoV1? WarmUp { get; set; }

    public List<RoundDtoV1>? Rounds { get; set; }

    public RoundDtoV1? CoolDown { get; set; }
}

internal sealed class RoundDtoV1
{
    public string? Id { get; set; }

    public string? Focus { get; set; }

    public long? DurationMs { get; set; }

    public int? RelativeDifficulty { get; set; }

    public long? RestAfterMs { get; set; }

    public IntervalsDtoV1? Intervals { get; set; }

    public List<DrillDtoV1>? Drills { get; set; }
}

internal sealed class IntervalsDtoV1
{
    public long? WorkMs { get; set; }

    public long? RestMs { get; set; }

    public int? Repetitions { get; set; }
}

internal sealed class DrillDtoV1
{
    public string? Id { get; set; }

    public string? Focus { get; set; }

    public string? ExecutionMode { get; set; }

    public long? DurationMs { get; set; }

    public long? CommandIntervalMs { get; set; }

    public long? RepeatIntervalMs { get; set; }

    public bool? IsFinisher { get; set; }

    public long? PerformTimeMs { get; set; }

    public List<TechniqueDtoV1>? Techniques { get; set; }
}

internal sealed class TechniqueDtoV1
{
    public string? Id { get; set; }

    public string? Category { get; set; }

    public string? Limb { get; set; }

    public string? TargetLevel { get; set; }
}
