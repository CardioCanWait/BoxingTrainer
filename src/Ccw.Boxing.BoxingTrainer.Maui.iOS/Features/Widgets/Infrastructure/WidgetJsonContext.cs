using System.Text.Json.Serialization;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Widgets;
using Ccw.Foundation.Widgets;

namespace Ccw.Boxing.BoxingTrainer.Maui.iOS.Features.Widgets.Infrastructure;

/// <summary>Supplies explicit JSON metadata for the host's shared widget documents, so they serialize in trimmed and AOT builds. Add a line per document type when a widget gets one.</summary>
[JsonSerializable(typeof(WidgetAppearanceSettings))]
[JsonSerializable(typeof(WidgetSnapshotEnvelope<SampleWidgetSnapshot>))]
public partial class WidgetJsonContext : JsonSerializerContext;
