using System.Text.Json.Serialization;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Widgets;

/// <summary>
/// The neutral live state of the starter's sample widget: when it was last refreshed and how many refreshes happened. On Android the
/// widget provider keeps it in the app preferences; on iOS the host and the Swift extension exchange it as a JSON document in the shared
/// App Group through Foundation's snapshot store. Replace it with the real data model of an app's widget. The JSON field names are the
/// contract with <c>WidgetSnapshotModels.swift</c>.
/// </summary>
/// <param name="PayloadVersion">The schema version of this document, <see cref="PureSampleWidgetSnapshot.CurrentVersion"/> for documents written by this build.</param>
/// <param name="ObservationUnixSeconds">The UTC moment of the refresh, in seconds since the Unix epoch.</param>
/// <param name="RefreshCount">How many refreshes have happened, starting at 1.</param>
public sealed record SampleWidgetSnapshot(
    [property: JsonPropertyName("payloadVersion")] int PayloadVersion,
    [property: JsonPropertyName("observationUnixSeconds")] long ObservationUnixSeconds,
    [property: JsonPropertyName("refreshCount")] int RefreshCount);
