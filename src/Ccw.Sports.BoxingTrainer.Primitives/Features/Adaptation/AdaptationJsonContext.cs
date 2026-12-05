using System.Text.Json.Serialization;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Adaptation;

/// <summary>Source-generated System.Text.Json metadata for the training-profile schema DTOs: no runtime reflection, trimming-safe, camelCase, indented, nulls omitted.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true)]
[JsonSerializable(typeof(TrainingProfileDocumentV1))]
[JsonSerializable(typeof(TrainingProfileDocumentV2))]
internal sealed partial class AdaptationJsonContext : JsonSerializerContext
{
}
