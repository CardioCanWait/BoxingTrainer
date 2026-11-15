using Android.Content;
using Android.Widget;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// Draws every home-screen widget with the shared sample figures of <see cref="PureWidgetPreviewSample"/> instead of stored data, by calling
/// the very same <c>Build</c> step the live providers use. <see cref="WidgetPreviewExportReceiver"/> turns these views into the static images the
/// launcher picker and the in-app widgets page show, at an illustrative size independent of the size a launcher gives a placed widget.
/// Previews are built under <see cref="PreviewWidgetId"/>, which is negative so that the pending intents the builders create can never match, and
/// so overwrite, the intents of a widget the user placed. Every kind of <see cref="AndroidWidgetCatalog"/> needs an entry here.
/// </summary>
internal static class WidgetPreviewFactory
{
    /// <summary>The widget id previews are drawn under; real widget ids are never negative.</summary>
    public const int PreviewWidgetId = -100_000;

    private const int OneCellDp = 96;
    private const int CellDp = 106;

    /// <summary>
    /// One widget kind that can be previewed: its <see cref="WidgetKinds"/> value, the size to draw at and the drawing step.
    /// <see cref="DrawableName"/> is the name of its static preview drawable and of the exported image file (see <see cref="PureWidgetPreviewCatalog"/>),
    /// so an exported image can be dropped into <c>Resources/drawable-nodpi</c> unchanged.
    /// </summary>
    internal sealed record Entry(string Kind, WidgetSizeDp Size, Func<Context, DateTimeOffset, RemoteViews?> Build)
    {
        public string DrawableName => PureWidgetPreviewCatalog.ImageName(Kind);
    }

    /// <summary>The previewable widgets in the order the app lists them, each drawn at a readable illustrative size.</summary>
    public static IReadOnlyList<Entry> Entries { get; } =
    [
        new(WidgetKinds.SampleWidget, Cells(2, 1), BuildSampleWidget),
    ];

    /// <summary>A comfortable illustrative size for picker images; live widget sizes are chosen by the launcher.</summary>
    private static WidgetSizeDp Cells(int columns, int rows) => new(CellDp * columns - 10, rows == 1 ? OneCellDp : CellDp * rows - 10);

    private static RemoteViews? BuildSampleWidget(Context context, DateTimeOffset now) =>
        SampleWidgetProvider.Build(context, PreviewWidgetId, SampleWidgetInput.From(PureWidgetPreviewSample.SampleSnapshot(now)) with { TimeZone = TimeZoneInfo.Utc });
}
