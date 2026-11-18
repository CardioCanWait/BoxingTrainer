using System.Text.Json.Serialization;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;

/// <summary>
/// Source-generated System.Text.Json metadata for the user-data schema DTOs: no runtime reflection, trimming-safe, and a single place that
/// fixes the wire formatting (camelCase, indented, nulls omitted) used by the <c>Pure*Json</c> user-data serializers.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true)]
[JsonSerializable(typeof(WorkoutPlanDocumentV1))]
[JsonSerializable(typeof(UserPreferencesDocumentV1))]
[JsonSerializable(typeof(WorkoutHistoryDocumentV1))]
[JsonSerializable(typeof(FavoriteWorkoutsDocumentV1))]
[JsonSerializable(typeof(WorkoutCheckpointDocumentV1))]
internal sealed partial class UserDataJsonContext : JsonSerializerContext
{
}
