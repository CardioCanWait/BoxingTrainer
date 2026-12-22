using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Versioned JSON contract for <see cref="WorkoutPlan"/>: a deterministic, human-readable export that reconstructs
/// the plan without loss (ids, sport/ruleset, objectives, every round, drill and technique, interval structure,
/// timings and generation provenance). The document carries <c>schemaVersion</c>; the reader reads it first and
/// dispatches to the matching reader, so a future version adds a reader (and optionally a migration) without
/// disturbing stored v1 files. Unsupported versions fail explicitly instead of being guessed at.
/// </summary>
public static class PureWorkoutPlanJson
{
    /// <summary>The schema version written by <see cref="Serialize"/>.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>Largest duration the domain accepts (24 hours) in milliseconds.</summary>
    private const long MaxDurationMs = 24L * 60 * 60 * 1000;

    /// <summary>Serializes <paramref name="plan"/> as a schema-version-1 JSON document.</summary>
    public static string Serialize(WorkoutPlan plan) =>
        JsonSerializer.Serialize(ToDocument(plan), WorkoutPlanJsonContext.Default.WorkoutPlanDocumentV1);

    /// <summary>Serializes <paramref name="plan"/> as a published workout file, with the focus names older apps read.</summary>
    internal static string SerializePublished(WorkoutPlan plan) =>
        JsonSerializer.Serialize(ToDocument(plan, PureWorkoutPlanWireNames.ToPublishedWire), WorkoutPlanJsonContext.Default.WorkoutPlanDocumentV1);

    /// <summary>Maps <paramref name="plan"/> to its schema-version-1 wire document without any intermediate text, for embedding in another document.</summary>
    internal static WorkoutPlanDocumentV1 ToDocument(WorkoutPlan plan) => ToDocument(plan, PureWorkoutPlanWireNames.ToWire);

    private static WorkoutPlanDocumentV1 ToDocument(WorkoutPlan plan, Func<WorkoutObjective, string> focusName)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return new WorkoutPlanDocumentV1
        {
            SchemaVersion = CurrentSchemaVersion,
            Workout = new WorkoutDtoV1
            {
                Id = plan.Id,
                Sport = PureWorkoutPlanWireNames.ToWire(plan.Sport),
                RulesetId = plan.RulesetId,
                Objective = focusName(plan.Objective),
                SkillLevel = PureWorkoutPlanWireNames.ToWire(plan.SkillLevel),
                TrainingMode = PureWorkoutPlanWireNames.ToWire(plan.TrainingMode),
                Intensity = plan.Intensity,
                TemplateId = plan.TemplateId,
                GeneratorVersion = plan.GeneratorVersion,
                RuleSetVersion = plan.RuleSetVersion,
                RandomSeed = plan.RandomSeed,
                GeneratedAtUtc = plan.GeneratedAtUtc,
                WarmUp = plan.WarmUp is null ? null : ToDto(plan.WarmUp, focusName),
                Rounds = plan.Rounds.Select(round => ToDto(round, focusName)).ToList(),
                CoolDown = plan.CoolDown is null ? null : ToDto(plan.CoolDown, focusName),
            },
        };
    }

    /// <summary>Reads a workout plan from JSON of any supported schema version.</summary>
    /// <exception cref="WorkoutPlanJsonException">The text is malformed, has no or an unsupported schema version, or violates the plan invariants.</exception>
    public static WorkoutPlan Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            if (!PureJsonSchemaVersion.TryRead(json, out var version))
            {
                throw new WorkoutPlanJsonException(WorkoutPlanJsonError.Malformed, "The document is empty.");
            }

            return version switch
            {
                null => throw new WorkoutPlanJsonException(WorkoutPlanJsonError.MissingSchemaVersion, "The document has no 'schemaVersion'."),
                1 => FromV1(JsonSerializer.Deserialize(json, WorkoutPlanJsonContext.Default.WorkoutPlanDocumentV1)
                    ?? throw new WorkoutPlanJsonException(WorkoutPlanJsonError.Malformed, "The document is empty.")),
                var other => throw UnsupportedVersion(other.Value),
            };
        }
        catch (JsonException ex)
        {
            throw new WorkoutPlanJsonException(WorkoutPlanJsonError.Malformed, $"The document is not valid workout-plan JSON: {ex.Message}", ex);
        }
        catch (DomainValidationException ex)
        {
            throw new WorkoutPlanJsonException(WorkoutPlanJsonError.InvalidContent, ex.Message, ex);
        }
    }

    /// <summary>Reads a plan from an already parsed document embedded in another document, applying the same version dispatch and error mapping as <see cref="Deserialize"/>.</summary>
    /// <exception cref="WorkoutPlanJsonException">The element is malformed, has no or an unsupported schema version, or violates the plan invariants.</exception>
    internal static WorkoutPlan FromElement(JsonElement element)
    {
        try
        {
            if (!PureJsonSchemaVersion.TryRead(element, out var version))
            {
                throw new WorkoutPlanJsonException(WorkoutPlanJsonError.Malformed, "The document is empty.");
            }

            return version switch
            {
                null => throw new WorkoutPlanJsonException(WorkoutPlanJsonError.MissingSchemaVersion, "The document has no 'schemaVersion'."),
                1 => FromV1(element.Deserialize(WorkoutPlanJsonContext.Default.WorkoutPlanDocumentV1)
                    ?? throw new WorkoutPlanJsonException(WorkoutPlanJsonError.Malformed, "The document is empty.")),
                var other => throw UnsupportedVersion(other.Value),
            };
        }
        catch (JsonException ex)
        {
            throw new WorkoutPlanJsonException(WorkoutPlanJsonError.Malformed, $"The document is not valid workout-plan JSON: {ex.Message}", ex);
        }
        catch (DomainValidationException ex)
        {
            throw new WorkoutPlanJsonException(WorkoutPlanJsonError.InvalidContent, ex.Message, ex);
        }
    }

    /// <summary>Maps <paramref name="plan"/> to its schema-version-1 JSON element, for embedding in another document without an intermediate text.</summary>
    internal static JsonElement ToElement(WorkoutPlan plan) =>
        JsonSerializer.SerializeToElement(ToDocument(plan), WorkoutPlanJsonContext.Default.WorkoutPlanDocumentV1);

    private static WorkoutPlanJsonException UnsupportedVersion(int version) => new(
        WorkoutPlanJsonError.UnsupportedSchemaVersion,
        $"Schema version {version} is not supported (supported: {CurrentSchemaVersion}).");

    private static RoundDtoV1 ToDto(RoundPlan round, Func<WorkoutObjective, string> focusName) => new()
    {
        Id = round.Id,
        Focus = focusName(round.Focus),
        DurationMs = ToMs(round.Duration),
        RelativeDifficulty = round.RelativeDifficulty,
        RestAfterMs = ToMs(round.RestAfter),
        Intervals = round.Intervals is null
            ? null
            : new IntervalsDtoV1
            {
                WorkMs = ToMs(round.Intervals.WorkDuration),
                RestMs = ToMs(round.Intervals.RestDuration),
                Repetitions = round.Intervals.Repetitions,
            },
        Drills = round.Drills.Select(drill => ToDto(drill, focusName)).ToList(),
    };

    private static DrillDtoV1 ToDto(DrillPlan drill, Func<WorkoutObjective, string> focusName) => new()
    {
        Id = drill.Id,
        Focus = focusName(drill.Focus),
        ExecutionMode = PureWorkoutPlanWireNames.ToWire(drill.ExecutionMode),
        DurationMs = ToMs(drill.Duration),
        CommandIntervalMs = ToMs(drill.CommandInterval),
        RepeatIntervalMs = drill.RepeatInterval is { } repeat ? ToMs(repeat) : null,
        IsFinisher = drill.IsFinisher,
        PerformTimeMs = drill.PerformTime is { } perform ? ToMs(perform) : null,
        Techniques = drill.Techniques.Select(t => new TechniqueDtoV1
        {
            Id = t.TechniqueId,
            Category = PureWorkoutPlanWireNames.ToWire(t.Category),
            Limb = PureWorkoutPlanWireNames.ToWire(t.Limb),
            TargetLevel = PureWorkoutPlanWireNames.ToWire(t.TargetLevel),
        }).ToList(),
    };

    private static WorkoutPlan FromV1(WorkoutPlanDocumentV1 document)
    {
        var w = document.Workout ?? throw Missing("workout");
        return new WorkoutPlan(
            id: w.Id ?? throw Missing("workout.id"),
            sport: PureWorkoutPlanWireNames.ParseSport(w.Sport),
            rulesetId: w.RulesetId ?? throw Missing("workout.rulesetId"),
            objective: PureWorkoutPlanWireNames.ParseObjective(w.Objective, "workout.objective"),
            skillLevel: PureWorkoutPlanWireNames.ParseSkillLevel(w.SkillLevel),
            trainingMode: PureWorkoutPlanWireNames.ParseTrainingMode(w.TrainingMode),
            intensity: w.Intensity ?? throw Missing("workout.intensity"),
            rounds: (w.Rounds ?? throw Missing("workout.rounds")).Select(FromDto).ToList(),
            warmUp: w.WarmUp is null ? null : FromDto(w.WarmUp),
            coolDown: w.CoolDown is null ? null : FromDto(w.CoolDown),
            templateId: w.TemplateId,
            generatorVersion: w.GeneratorVersion,
            ruleSetVersion: w.RuleSetVersion,
            randomSeed: w.RandomSeed,
            generatedAtUtc: w.GeneratedAtUtc);
    }

    private static RoundPlan FromDto(RoundDtoV1? r) => FromDtoCore(r ?? throw Missing("round"));

    private static RoundPlan FromDtoCore(RoundDtoV1 r) => new(
        id: r.Id ?? throw Missing("round.id"),
        focus: PureWorkoutPlanWireNames.ParseObjective(r.Focus, "round.focus"),
        duration: FromMs(r.DurationMs, "round.durationMs"),
        drills: (r.Drills ?? throw Missing("round.drills")).Select(FromDto).ToList(),
        relativeDifficulty: r.RelativeDifficulty ?? throw Missing("round.relativeDifficulty"),
        restAfter: FromMs(r.RestAfterMs, "round.restAfterMs"),
        intervals: r.Intervals is null
            ? null
            : new IntervalSchedule(
                FromMs(r.Intervals.WorkMs, "intervals.workMs"),
                FromMs(r.Intervals.RestMs, "intervals.restMs"),
                r.Intervals.Repetitions ?? throw Missing("intervals.repetitions")));

    private static DrillPlan FromDto(DrillDtoV1? d) => FromDtoCore(d ?? throw Missing("drill"));

    private static DrillPlan FromDtoCore(DrillDtoV1 d) => new(
        id: d.Id ?? throw Missing("drill.id"),
        focus: PureWorkoutPlanWireNames.ParseObjective(d.Focus, "drill.focus"),
        executionMode: PureWorkoutPlanWireNames.ParseExecutionMode(d.ExecutionMode),
        techniques: (d.Techniques ?? throw Missing("drill.techniques")).Select(FromDto).ToList(),
        duration: FromMs(d.DurationMs, "drill.durationMs"),
        commandInterval: FromMs(d.CommandIntervalMs, "drill.commandIntervalMs"),
        repeatInterval: d.RepeatIntervalMs is { } repeat ? FromMs(repeat, "drill.repeatIntervalMs") : null,
        isFinisher: d.IsFinisher ?? throw Missing("drill.isFinisher"),
        performTime: d.PerformTimeMs is { } perform ? FromMs(perform, "drill.performTimeMs") : null);

    private static TechniqueCall FromDto(TechniqueDtoV1? t) => FromDtoCore(t ?? throw Missing("technique"));

    private static TechniqueCall FromDtoCore(TechniqueDtoV1 t) => new(
        t.Id ?? throw Missing("technique.id"),
        PureWorkoutPlanWireNames.ParseCategory(t.Category),
        PureWorkoutPlanWireNames.ParseLimb(t.Limb),
        PureWorkoutPlanWireNames.ParseTargetLevel(t.TargetLevel));

    private static long ToMs(TimeSpan value) => value.Ticks / TimeSpan.TicksPerMillisecond;

    private static TimeSpan FromMs(long? ms, string field)
    {
        var value = ms ?? throw Missing(field);
        // Domain bounds durations to 24h; reject larger values here so TimeSpan conversion cannot overflow.
        if (value < 0 || value > MaxDurationMs)
        {
            throw new WorkoutPlanJsonException(WorkoutPlanJsonError.InvalidContent, $"'{field}' is out of range.");
        }

        return TimeSpan.FromMilliseconds(value);
    }

    private static WorkoutPlanJsonException Missing(string field) =>
        new(WorkoutPlanJsonError.InvalidContent, $"'{field}' is required.");
}
