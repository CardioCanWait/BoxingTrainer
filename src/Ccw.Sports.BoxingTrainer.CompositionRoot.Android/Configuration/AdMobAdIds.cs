namespace Ccw.Sports.BoxingTrainer.CompositionRoot.Android.Configuration;

/// <summary>
/// AdMob ids for the Android build, resolved from string resources at runtime so one code path serves every
/// environment and store. Dev uses Google's sample ids, while Prod uses the app's registered ids. The resource files live under the Maui head's
/// <c>Platforms/Android/Environments/&lt;CcwEnvironment&gt;/</c> and are selected by MSBuild; the App ID is also
/// referenced by the manifest meta-data. Consumed by <c>PlatformCompositionExtensions</c> when it registers AdMob.
/// </summary>
internal static class AdMobAdIds
{
    /// <summary>AdMob Android App ID (resource <c>admob_app_id</c>, also read by the manifest).</summary>
    internal static string AppId => AndroidStringResources.Get("admob_app_id");

    /// <summary>Interstitial ad unit for the periodic support prompt ("support" slot).</summary>
    internal static string Interstitial => AndroidStringResources.Get("ccw_admob_interstitial_unit");

    /// <summary>Interstitial ad unit shown once the workout completes.</summary>
    internal static string WorkoutCompleteInterstitial => AndroidStringResources.Get("ccw_admob_workout_complete_interstitial_unit");

    /// <summary>Rewarded ad unit for the widget unlock flow ("widget.unlock" slot).</summary>
    internal static string WidgetUnlockRewarded => AndroidStringResources.Get("ccw_admob_widget_unlock_rewarded_unit");

    /// <summary>Banner ad unit shown at the bottom of the Widget Settings screen.</summary>
    internal static string WidgetSettingsBanner => AndroidStringResources.Get("ccw_admob_widget_settings_banner_unit");

    /// <summary>Banner ad unit shown on the workout rest screen.</summary>
    internal static string WorkoutRestBanner => AndroidStringResources.Get("ccw_admob_workout_rest_banner_unit");

    /// <summary>
    /// Ad slot keys — must match the <c>SlotKey</c> attribute on the corresponding
    /// <c>AdBannerView</c> in XAML.
    /// </summary>
    internal static class Slots
    {
        internal const string WidgetSettings = "widget_settings_banner";
        internal const string WorkoutRest = "workout_rest_banner";
    }
}
