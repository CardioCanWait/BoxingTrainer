using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using Ccw.Foundation.Abstractions;

namespace Ccw.Sports.BoxingTrainer.Maui.iOS.Features.Widgets.Infrastructure;

/// <summary>
/// Publishes the user's widget appearance choices (read from the app settings the widgets page writes) as the bounded settings document in the shared
/// App Group, where the Swift extension reads it. The write is atomic and a document written by a future app version is preserved. The settings keys
/// are <see cref="WidgetSettingsKeys"/>, the same ones the Android widget reads from its preferences.
/// </summary>
public sealed class IosWidgetSettingsWriter(ISettings settings)
{
    /// <summary>Writes the settings document; false when a newer version's document was kept instead.</summary>
    public bool Publish(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var value = PureWidgetAppearanceSettings.Create(
            settings.GetString(WidgetSettingsKeys.BackgroundColor, "#1E1E1E"),
            settings.GetDouble(WidgetSettingsKeys.BackgroundOpacity, 1),
            settings.GetDouble(WidgetSettingsKeys.RefreshIntervalMinutes, 60),
            settings.GetString(WidgetSettingsKeys.AppleAppearance, "custom"));
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, WidgetJsonContext.Default.WidgetAppearanceSettings);
        return IosAppGroupDocumentWriter.Write(WidgetStorage.SettingsFileName, bytes, HasFutureVersion, cancellationToken);
    }

    private static bool HasFutureVersion(string path) =>
        File.Exists(path) && PureWidgetAppearanceSettings.IsFutureVersion(File.ReadAllBytes(path));
}
