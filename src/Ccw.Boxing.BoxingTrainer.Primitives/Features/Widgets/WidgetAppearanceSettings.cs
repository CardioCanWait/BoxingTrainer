using System.Text.Json.Serialization;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Widgets;

/// <summary>
/// The host-owned appearance and refresh preferences handed to the native widgets. On iOS it is serialized into the shared App Group
/// settings document that the Swift extension decodes; on Android the same values are kept in the app preferences the widget provider reads.
/// The field names are the JSON contract with Swift (<c>WidgetSettings.swift</c>), so renaming one breaks the extension silently.
/// <see cref="PureWidgetAppearanceSettings.Create"/> is the only place that builds a bounded instance.
/// </summary>
/// <param name="SettingsVersion">The document schema version; native readers ignore documents with a newer version.</param>
/// <param name="BackgroundColorHex">The widget background as <c>#RRGGBB</c>.</param>
/// <param name="BackgroundOpacity">The background opacity from 0 to 1; only Android applies it, iOS draws the custom colour opaque.</param>
/// <param name="RefreshIntervalMinutes">How often the widget refreshes itself, 5 to 10080 minutes.</param>
/// <param name="AppleAppearance">Either <c>custom</c> (the chosen colour) or <c>system</c> (the platform look); unknown values mean <c>custom</c>.</param>
public sealed record WidgetAppearanceSettings(
    [property: JsonPropertyName("settingsVersion")] int SettingsVersion,
    [property: JsonPropertyName("backgroundColorHex")] string BackgroundColorHex,
    [property: JsonPropertyName("backgroundOpacity")] double BackgroundOpacity,
    [property: JsonPropertyName("refreshIntervalMinutes")] int RefreshIntervalMinutes,
    [property: JsonPropertyName("appleAppearance")] string AppleAppearance = "custom");
