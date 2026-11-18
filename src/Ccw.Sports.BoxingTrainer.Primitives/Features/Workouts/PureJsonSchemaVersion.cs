using System.Text;
using System.Text.Json;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// The one lightweight version check shared by every versioned JSON reader of the app (workout plans, user data, the curated catalog): it scans the
/// top-level object of a document with a forward-only <see cref="Utf8JsonReader"/> for <c>schemaVersion</c> without materialising any DTO, so the reader
/// can pick the matching version-specific deserializer (or reject an unknown version) before the full payload is parsed once into the right shape.
/// </summary>
internal static class PureJsonSchemaVersion
{
    private static ReadOnlySpan<byte> PropertyName => "schemaVersion"u8;

    /// <summary>
    /// Reads the <c>schemaVersion</c> of a JSON document. Returns false when the document is the JSON literal <c>null</c> (an empty document); otherwise true with
    /// <paramref name="version"/> set to the number, or null when the property is absent or null. The whole document is validated while scanning, and a repeated
    /// property wins by its last occurrence, exactly as the serializer would read it.
    /// </summary>
    /// <exception cref="JsonException">The text is not a single JSON object (or null), is malformed, or <c>schemaVersion</c> is not an integer.</exception>
    public static bool TryRead(string json, out int? version)
    {
        ArgumentNullException.ThrowIfNull(json);
        version = null;
        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
        if (!reader.Read())
        {
            throw new JsonException("The document contains no JSON.");
        }

        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                EnsureNoTrailingContent(ref reader);
                return false;
            case JsonTokenType.StartObject:
                break;
            default:
                throw new JsonException("The document must be a JSON object.");
        }

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var isVersion = reader.ValueTextEquals(PropertyName);
            reader.Read();
            if (isVersion)
            {
                version = reader.TokenType switch
                {
                    JsonTokenType.Null => null,
                    JsonTokenType.Number when reader.TryGetInt32(out var number) => number,
                    _ => throw new JsonException("'schemaVersion' must be an integer."),
                };
            }
            else
            {
                reader.Skip();
            }
        }

        EnsureNoTrailingContent(ref reader);
        return true;
    }

    /// <summary>
    /// The same check for a document that is already parsed (a document embedded in another one): false for a JSON <c>null</c>, otherwise true with the
    /// version of the last <c>schemaVersion</c> property, or null when it is absent or null.
    /// </summary>
    /// <exception cref="JsonException">The element is not an object (or null), or <c>schemaVersion</c> is not an integer.</exception>
    public static bool TryRead(JsonElement document, out int? version)
    {
        version = null;
        switch (document.ValueKind)
        {
            case JsonValueKind.Null:
                return false;
            case JsonValueKind.Object:
                break;
            default:
                throw new JsonException("The document must be a JSON object.");
        }

        foreach (var property in document.EnumerateObject())
        {
            if (!property.NameEquals(PropertyName))
            {
                continue;
            }

            version = property.Value.ValueKind switch
            {
                JsonValueKind.Null => null,
                JsonValueKind.Number when property.Value.TryGetInt32(out var number) => number,
                _ => throw new JsonException("'schemaVersion' must be an integer."),
            };
        }

        return true;
    }

    private static void EnsureNoTrailingContent(ref Utf8JsonReader reader)
    {
        if (reader.Read())
        {
            throw new JsonException("The document has content after the JSON value.");
        }
    }
}
