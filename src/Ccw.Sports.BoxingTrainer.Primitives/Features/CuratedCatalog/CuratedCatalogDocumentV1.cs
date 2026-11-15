namespace Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;

// Wire DTOs for catalog.json schema version 1. Property names are the contract: renaming one is a breaking change
// and needs a new schema version. Unknown properties are ignored so additive changes stay readable.

internal sealed class CatalogSchemaVersionProbe
{
    public int? SchemaVersion { get; set; }
}

internal sealed class CuratedCatalogDocumentV1
{
    public int SchemaVersion { get; set; }

    public int? CatalogVersion { get; set; }

    public List<CuratedCatalogEntryDtoV1?>? Workouts { get; set; }
}

internal sealed class CuratedCatalogEntryDtoV1
{
    public string? Id { get; set; }

    public int? Version { get; set; }

    public string? Path { get; set; }

    public string? Sha256 { get; set; }

    public long? SizeBytes { get; set; }
}
