namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;

/// <summary>
/// The widget kind identifiers shared by the host app and the native widgets. On iOS the kind is the WidgetKit <c>kind</c> the host passes to
/// the timeline reloader, so each value must equal the matching constant of the Swift extension in <c>native/AppleWidgets</c> (its XCTests
/// assert the same literal). On Android the same value tags the widget in the gallery, the pin request and the preview image catalog.
/// Starter widgets: add one constant per widget and list it in <see cref="All"/>.
/// </summary>
public static class WidgetKinds
{
    /// <summary>The one dummy widget the starter ships on every platform; replace it with the app's real widgets.</summary>
    public const string SampleWidget = "SampleWidget";

    /// <summary>Every widget kind of the app, in the order the native extension declares them.</summary>
    public static IReadOnlyList<string> All { get; } = [SampleWidget];
}
