using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using System.Text;
using System.Text.Json;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.CuratedCatalog;

/// <summary>
/// Versioned JSON contract of the remote <c>catalog.json</c>. Like the workout-plan contract it carries
/// <c>schemaVersion</c>, which the reader checks first: an unknown future version fails explicitly
/// (<see cref="CuratedCatalogError.UnsupportedSchemaVersion"/>) so an old app keeps its cache instead of guessing.
/// </summary>
public static class PureCuratedCatalogJson
{
    /// <summary>The schema version written by <see cref="Serialize"/>.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>Serializes <paramref name="catalog"/> as a schema-version-1 document.</summary>
    public static string Serialize(CuratedCatalogManifest catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var document = new CuratedCatalogDocumentV1
        {
            SchemaVersion = CurrentSchemaVersion,
            CatalogVersion = catalog.CatalogVersion,
            Workouts = catalog.Entries.Select(e => (CuratedCatalogEntryDtoV1?)new CuratedCatalogEntryDtoV1
            {
                Id = e.Id,
                Version = e.Version,
                Path = e.Path,
                Sha256 = e.Sha256,
                SizeBytes = e.SizeBytes,
            }).ToList(),
        };

        return JsonSerializer.Serialize(document, CuratedCatalogJsonContext.Default.CuratedCatalogDocumentV1);
    }

    /// <summary>Reads a catalog from UTF-8 bytes (strict decoding) of any supported schema version.</summary>
    /// <exception cref="CuratedCatalogException">The bytes are not valid UTF-8 or the document is rejected as by <see cref="Deserialize(string)"/>.</exception>
    public static CuratedCatalogManifest Deserialize(ReadOnlySpan<byte> utf8)
    {
        try
        {
            return Deserialize(new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(utf8));
        }
        catch (DecoderFallbackException ex)
        {
            throw new CuratedCatalogException(CuratedCatalogError.Malformed, "The document is not valid UTF-8.", ex);
        }
    }

    /// <summary>Reads a catalog of any supported schema version.</summary>
    /// <exception cref="CuratedCatalogException">The text is malformed, has no or an unsupported schema version, or an entry is invalid.</exception>
    public static CuratedCatalogManifest Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            if (!PureJsonSchemaVersion.TryRead(json, out var version))
            {
                throw new CuratedCatalogException(CuratedCatalogError.Malformed, "The document is empty.");
            }

            return version switch
            {
                null => throw new CuratedCatalogException(CuratedCatalogError.MissingSchemaVersion, "The document has no 'schemaVersion'."),
                1 => FromV1(JsonSerializer.Deserialize(json, CuratedCatalogJsonContext.Default.CuratedCatalogDocumentV1)
                    ?? throw new CuratedCatalogException(CuratedCatalogError.Malformed, "The document is empty.")),
                var other => throw new CuratedCatalogException(
                    CuratedCatalogError.UnsupportedSchemaVersion,
                    $"Schema version {other} is not supported (supported: {CurrentSchemaVersion})."),
            };
        }
        catch (JsonException ex)
        {
            throw new CuratedCatalogException(CuratedCatalogError.Malformed, $"The document is not valid catalog JSON: {ex.Message}", ex);
        }
    }

    private static CuratedCatalogManifest FromV1(CuratedCatalogDocumentV1 document)
    {
        var dtos = document.Workouts ?? throw Missing("workouts");
        return new CuratedCatalogManifest(
            document.CatalogVersion ?? throw Missing("catalogVersion"),
            dtos.Select(FromDto).ToList());
    }

    private static CuratedCatalogEntry FromDto(CuratedCatalogEntryDtoV1? dto)
    {
        var d = dto ?? throw Missing("workouts[]");
        return new CuratedCatalogEntry(
            d.Id ?? throw Missing("workouts[].id"),
            d.Version ?? throw Missing("workouts[].version"),
            d.Path ?? throw Missing("workouts[].path"),
            d.Sha256 ?? throw Missing("workouts[].sha256"),
            d.SizeBytes ?? throw Missing("workouts[].sizeBytes"));
    }

    private static CuratedCatalogException Missing(string field) =>
        new(CuratedCatalogError.InvalidContent, $"'{field}' is required.");
}
