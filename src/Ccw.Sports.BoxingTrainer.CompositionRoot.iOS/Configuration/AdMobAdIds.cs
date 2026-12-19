namespace Ccw.Sports.BoxingTrainer.CompositionRoot.iOS.Configuration;

/// <summary>
/// Supplies the registered iOS app identifier and environment-selected ad units.
/// </summary>
internal static class AdMobAdIds
{
    internal const string AppId = "ca-app-pub-3830541573761300~1865270375";
    internal static string Interstitial => IosBuildConfiguration.GetRequiredString("CcwAdMobInterstitial");
    internal static string WorkoutCompleteInterstitial => IosBuildConfiguration.GetRequiredString("CcwAdMobWorkoutCompleteInterstitial");
    internal static string WidgetUnlockRewarded => IosBuildConfiguration.GetRequiredString("CcwAdMobRewarded");
    internal static string WidgetSettingsBanner => IosBuildConfiguration.GetRequiredString("CcwAdMobBanner");
    internal static string WorkoutRestBanner => IosBuildConfiguration.GetRequiredString("CcwAdMobRestBanner");

    /// <summary>Shares the banner slot key with the Widget Settings view registration.</summary>
    internal static class Slots
    {
        internal const string WidgetSettings = "widget_settings_banner";
        internal const string WorkoutRest = "workout_rest_banner";
    }
}
