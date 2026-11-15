using System.Buffers;
using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Planning;

/// <summary>
/// Writes the review documents exported for LLM-assisted sports-science quality review: one per workout (schema version 1) holding the generation request,
/// the full workout in the <see cref="PureWorkoutPlanJson"/> format, the deterministic validation report, the quality score with its components and metrics,
/// and a short list of review questions; plus an index over a batch. Output is deterministic, camelCase, indented and written with
/// <see cref="Utf8JsonWriter"/> (no reflection), so identical input yields byte-identical files.
/// </summary>
public static class PureWorkoutReviewJson
{
    /// <summary>The schema version written by <see cref="Serialize"/> and <see cref="SerializeIndex"/>.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>Questions embedded in every review document to steer the reviewer; they ask for judgement, not for restating the numbers.</summary>
    public static IReadOnlyList<string> ReviewQuestions { get; } =
    [
        "Is the rest between rounds appropriate for the objective, intensity and skill level, and is the stated work/rest structure defensible without claiming a specific physiological adaptation?",
        "Do the rounds form a coherent progression (or clearly separate focuses), with earlier techniques revisited rather than random novelty?",
        "Are the combinations realistic for the sport and skill level, and is the pacing (command interval, round length) achievable and safe?",
        "Are the warm-up and cooldown suitable, and are any total or per-round durations unreasonable?",
        "List concrete problems with the round, drill or technique id, and rate the workout overall from 1 (unusable) to 5 (excellent).",
    ];

    /// <summary>Serializes one workout with its validation and score.</summary>
    /// <param name="plan">The workout.</param>
    /// <param name="report">Its validation report.</param>
    /// <param name="score">Its quality score.</param>
    /// <param name="request">The request it was planned from, when known.</param>
    public static string Serialize(WorkoutPlan plan, WorkoutValidationReport report, WorkoutQualityScore score, WorkoutPlanRequest? request = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(score);
        return Write(writer =>
        {
            writer.WriteStartObject();
            writer.WriteNumber("schemaVersion", CurrentSchemaVersion);
            writer.WriteString("kind", "workoutReview");
            if (request is not null)
            {
                WriteRequest(writer, request);
            }

            writer.WritePropertyName("plan");
            using (var planDocument = JsonDocument.Parse(PureWorkoutPlanJson.Serialize(plan)))
            {
                planDocument.RootElement.GetProperty("workout").WriteTo(writer);
            }

            WriteValidation(writer, report);
            WriteQuality(writer, score);
            writer.WriteStartArray("reviewQuestions");
            foreach (var question in ReviewQuestions)
            {
                writer.WriteStringValue(question);
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        });
    }

    /// <summary>One line of a batch index.</summary>
    /// <param name="Id">Workout id.</param>
    /// <param name="File">File name of the review document.</param>
    /// <param name="Total">Quality score total.</param>
    /// <param name="IsValid">Whether validation found no errors.</param>
    /// <param name="Errors">Number of validation errors.</param>
    /// <param name="Warnings">Number of validation warnings.</param>
    public sealed record IndexEntry(string Id, string File, double Total, bool IsValid, int Errors, int Warnings);

    /// <summary>One workout of a batch that could not be planned.</summary>
    /// <param name="Id">Workout id.</param>
    /// <param name="Message">Why planning failed.</param>
    public sealed record IndexFailure(string Id, string Message);

    /// <summary>Serializes the index over a batch: the exported workouts in order and the ones that could not be planned.</summary>
    public static string SerializeIndex(IEnumerable<IndexEntry> entries, IEnumerable<IndexFailure> failures)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(failures);
        return Write(writer =>
        {
            writer.WriteStartObject();
            writer.WriteNumber("schemaVersion", CurrentSchemaVersion);
            writer.WriteString("kind", "workoutReviewIndex");
            writer.WriteStartArray("workouts");
            foreach (var entry in entries)
            {
                writer.WriteStartObject();
                writer.WriteString("id", entry.Id);
                writer.WriteString("file", entry.File);
                writer.WriteNumber("total", entry.Total);
                writer.WriteBoolean("isValid", entry.IsValid);
                writer.WriteNumber("errors", entry.Errors);
                writer.WriteNumber("warnings", entry.Warnings);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteStartArray("failures");
            foreach (var failure in failures)
            {
                writer.WriteStartObject();
                writer.WriteString("id", failure.Id);
                writer.WriteString("message", failure.Message);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        });
    }

    private static void WriteRequest(Utf8JsonWriter writer, WorkoutPlanRequest request)
    {
        writer.WriteStartObject("request");
        writer.WriteString("sport", PureWorkoutPlanWireNames.ToWire(request.Sport));
        if (request.RulesetId is not null)
        {
            writer.WriteString("rulesetId", request.RulesetId);
        }

        writer.WriteString("skillLevel", PureWorkoutPlanWireNames.ToWire(request.Skill));
        writer.WriteString("objective", PureWorkoutPlanWireNames.ToWire(request.Objective));
        writer.WriteString("strategy", CamelCase(request.Strategy.ToString()));
        writer.WriteNumber("roundCount", request.RoundCount);
        writer.WriteNumber("roundDurationMs", (long)request.RoundDuration.TotalMilliseconds);
        writer.WriteNumber("intensity", request.Intensity);
        writer.WriteNumber("seed", request.Seed);
        writer.WriteString("trainingMode", PureWorkoutPlanWireNames.ToWire(request.TrainingMode));
        writer.WriteBoolean("includeWarmUp", request.IncludeWarmUp);
        writer.WriteBoolean("includeCoolDown", request.IncludeCoolDown);
        writer.WriteBoolean("allowConditioning", request.AllowConditioning);
        writer.WriteEndObject();
    }

    private static void WriteValidation(Utf8JsonWriter writer, WorkoutValidationReport report)
    {
        writer.WriteStartObject("validation");
        writer.WriteBoolean("isValid", report.IsValid);
        writer.WriteNumber("errors", report.ErrorCount);
        writer.WriteNumber("warnings", report.WarningCount);
        writer.WriteStartArray("issues");
        foreach (var issue in report.Issues)
        {
            writer.WriteStartObject();
            writer.WriteString("code", CamelCase(issue.Code.ToString()));
            writer.WriteString("severity", CamelCase(issue.Severity.ToString()));
            writer.WriteString("location", issue.Location);
            writer.WriteString("message", issue.Message);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void WriteQuality(Utf8JsonWriter writer, WorkoutQualityScore score)
    {
        writer.WriteStartObject("quality");
        writer.WriteNumber("total", score.Total);
        writer.WriteStartArray("components");
        foreach (var component in score.Components)
        {
            writer.WriteStartObject();
            writer.WriteString("name", component.Name);
            writer.WriteNumber("score", component.Score);
            writer.WriteNumber("weight", component.Weight);
            writer.WriteString("detail", component.Detail);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        var metrics = score.Metrics;
        writer.WriteStartObject("metrics");
        writer.WriteNumber("totalDurationMs", (long)metrics.TotalDuration.TotalMilliseconds);
        writer.WriteNumber("trainingDurationMs", (long)metrics.TrainingDuration.TotalMilliseconds);
        writer.WriteNumber("workDurationMs", (long)metrics.WorkDuration.TotalMilliseconds);
        writer.WriteNumber("restDurationMs", (long)metrics.RestDuration.TotalMilliseconds);
        writer.WriteNumber("idleDurationMs", (long)metrics.IdleDuration.TotalMilliseconds);
        writer.WriteNumber("restToWorkRatio", Math.Round(metrics.RestToWorkRatio, 3));
        writer.WriteNumber("roundCount", metrics.RoundCount);
        writer.WriteNumber("drillCount", metrics.DrillCount);
        writer.WriteNumber("techniqueCallCount", metrics.TechniqueCallCount);
        writer.WriteNumber("distinctTechniqueCount", metrics.DistinctTechniqueCount);
        writer.WriteNumber("maxTechniqueShare", Math.Round(metrics.MaxTechniqueShare, 3));
        writer.WriteNumber("meanRoundDifficulty", Math.Round(metrics.MeanRoundDifficulty, 2));
        writer.WriteNumber("finisherCount", metrics.FinisherCount);
        writer.WriteStartObject("categoryCounts");
        foreach (var (category, count) in metrics.CategoryCounts)
        {
            writer.WriteNumber(CamelCase(category), count);
        }

        writer.WriteEndObject();
        writer.WriteEndObject();
        writer.WriteEndObject();
    }

    private static string Write(Action<Utf8JsonWriter> write)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true, NewLine = "\n" }))
        {
            write(writer);
        }

        return System.Text.Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    private static string CamelCase(string name) => name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name[1..];
}
