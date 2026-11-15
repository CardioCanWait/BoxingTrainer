namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;

/// <summary>
/// The one place that says which preview image belongs to which widget kind. The Android widget picker (the <c>previewImage</c> drawable), the
/// exporter that draws that image and the in-app widgets page all use these names, so a widget cannot be previewed under two different names.
/// Image names are lowercase with underscores because Android resource file names allow nothing else.
/// </summary>
public static class PureWidgetPreviewCatalog
{
    private static readonly Dictionary<string, string> ImageNames = new()
    {
        [WidgetKinds.SampleWidget] = "widget_preview_sample",
    };

    /// <summary>The name (without extension) of the preview image for a widget kind; throws for a kind without one.</summary>
    public static string ImageName(string widgetKind) =>
        ImageNames.TryGetValue(widgetKind, out var name)
            ? name
            : throw new ArgumentOutOfRangeException(nameof(widgetKind), widgetKind, "The widget kind has no preview image.");
}
