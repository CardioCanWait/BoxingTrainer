using Ccw.Boxing.BoxingTrainer.Primitives.Features.Widgets;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Widgets.ViewModels;

/// <summary>
/// One card of the widgets page: what a widget is called, one sentence on what it shows, and the name of its preview image. The image is the same one the
/// Android widget picker shows (drawn by the real widget code from sample data, see <see cref="PureWidgetPreviewCatalog"/>), so the page and the picker always
/// agree. <see cref="WidgetSettingsViewModel"/> exposes the list; the page binds it to a repeating layout. Add one card per widget the app declares in <see cref="WidgetKinds"/>.
/// </summary>
public sealed record WidgetPreviewCard(string WidgetKind, string Name, string Description, string Image)
{
    /// <summary>
    /// All widgets the app offers, in the order of <see cref="WidgetKinds.All"/>, with their names and descriptions in the language in effect now. The list is built on every
    /// access, not cached, because the user can change the app language while the app runs and a cached card would keep showing the previous language.
    /// </summary>
    public static IReadOnlyList<WidgetPreviewCard> All =>
    [
        Create(WidgetKinds.SampleWidget, AppResources.WidgetSampleName, AppResources.WidgetSampleDescription),
    ];

    private static WidgetPreviewCard Create(string kind, string name, string description) =>
        new(kind, name, description, PureWidgetPreviewCatalog.ImageName(kind));
}
