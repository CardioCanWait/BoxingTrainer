namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;

/// <summary>
/// The fixed figures every widget preview is drawn from: the Android picker preview, the generated preview image and the in-app widgets
/// page all use them, so a preview never shows different numbers from another one. Everything derives from the moment passed in and from
/// constants, never from the network, the clock or stored user data. The renderers (the Android provider, the iOS SwiftUI view) turn
/// these figures into pixels; this is separate from the live state, which <see cref="PureSampleWidgetSnapshot"/> advances.
/// </summary>
public static class PureWidgetPreviewSample
{
    /// <summary>The refresh counter the sample widget preview shows.</summary>
    public const int RefreshCount = 7;

    /// <summary>The moment every preview image shows as "last refreshed" (2026-01-15 09:41 UTC), as Unix seconds. The Swift sample uses the same value (<c>WidgetNativeContractTests</c> guards it).</summary>
    public const long PreviewMomentUnixSeconds = 1_768_470_060;

    /// <summary>The fixed moment the preview images are drawn for, so regenerating them from unchanged sources gives the same pictures instead of embedding the time of the run.</summary>
    public static DateTimeOffset PreviewMoment { get; } = DateTimeOffset.FromUnixTimeSeconds(PreviewMomentUnixSeconds);

    /// <summary>The sample widget state for a preview taken at <paramref name="nowUtc"/>.</summary>
    public static SampleWidgetSnapshot SampleSnapshot(DateTimeOffset nowUtc)
        => new(PureSampleWidgetSnapshot.CurrentVersion, nowUtc.ToUnixTimeSeconds(), RefreshCount);
}
