using System.Text.Json.Serialization;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>
/// Source-generated System.Text.Json metadata for the catalog DTOs: no runtime reflection, trimming-safe, and the
/// single place that fixes the wire formatting (camelCase, indented, nulls omitted) used by <see cref="PureCuratedCatalogJson"/>.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true)]
[JsonSerializable(typeof(CatalogSchemaVersionProbe))]
[JsonSerializable(typeof(CuratedCatalogDocumentV1))]
internal sealed partial class CuratedCatalogJsonContext : JsonSerializerContext
{
}
