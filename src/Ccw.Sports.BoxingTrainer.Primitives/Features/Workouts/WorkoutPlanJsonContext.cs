using System.Text.Json.Serialization;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Source-generated System.Text.Json metadata for the schema DTOs: no runtime reflection, trimming-safe, and a single
/// place that fixes the wire formatting (camelCase, indented, nulls omitted) used by <see cref="PureWorkoutPlanJson"/>.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true)]
[JsonSerializable(typeof(SchemaVersionProbe))]
[JsonSerializable(typeof(WorkoutPlanDocumentV1))]
internal sealed partial class WorkoutPlanJsonContext : JsonSerializerContext
{
}
