using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// The one list of the app's widgets on Android: which provider class implements which widget kind. The pin adapter looks the provider up here
/// when the user taps Add on the widgets page, and the preview pipeline draws its images from the same entries, so a widget added here is
/// automatically pinnable and previewable. A kind declared in <see cref="WidgetKinds.All"/> needs an entry here.
/// </summary>
internal static class AndroidWidgetCatalog
{
    /// <summary>A widget kind and the AppWidget provider type that draws it.</summary>
    internal sealed record Entry(string Kind, Type Provider);

    /// <summary>Every widget of the app, in the order of <see cref="WidgetKinds.All"/>.</summary>
    internal static IReadOnlyList<Entry> Entries { get; } = [new Entry(WidgetKinds.SampleWidget, typeof(SampleWidgetProvider))];
}
