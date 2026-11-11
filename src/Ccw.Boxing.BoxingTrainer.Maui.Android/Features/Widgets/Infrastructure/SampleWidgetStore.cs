using Ccw.Boxing.BoxingTrainer.Primitives.Features.Widgets;
using Microsoft.Maui.Storage;

namespace Ccw.Boxing.BoxingTrainer.Maui.Android.Features.Widgets.Infrastructure;

/// <summary>
/// Persists the sample widget's live state (<see cref="SampleWidgetSnapshot"/>) in the app preferences as the shared JSON document, so the provider
/// can redraw after a process restart without the app running. This is the starter's stand-in for an app's real widget data store; the refresh
/// manager writes it and the provider reads it.
/// </summary>
internal static class SampleWidgetStore
{
    private const string SnapshotKey = "sample_widget_snapshot";

    /// <summary>The stored state, or null before the first refresh or when the stored text is unusable.</summary>
    public static SampleWidgetSnapshot? Load() => PureSampleWidgetSnapshot.TryDeserialize(Preferences.Get(SnapshotKey, string.Empty));

    /// <summary>Stores <paramref name="snapshot"/> as the current state.</summary>
    public static void Save(SampleWidgetSnapshot snapshot) => Preferences.Set(SnapshotKey, PureSampleWidgetSnapshot.Serialize(snapshot));
}
