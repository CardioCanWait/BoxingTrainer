namespace Ccw.Boxing.BoxingTrainer.CompositionRoot.iOS.Configuration;

/// <summary>
/// Supplies the registered iOS app identifier and environment-selected ad units.
/// Dev ships Google's test units while preserving the real app id for UMP messages.
/// </summary>
internal static class AdMobAdIds
{
    internal const string AppId = "ca-app-pub-REPLACE_WITH_IOS_APP_ID~REPLACE";
    internal static string Interstitial => IosBuildConfiguration.GetRequiredString("CcwAdMobInterstitial");
    internal static string WidgetUnlockRewarded => IosBuildConfiguration.GetRequiredString("CcwAdMobRewarded");
    internal static string WidgetSettingsBanner => IosBuildConfiguration.GetRequiredString("CcwAdMobBanner");

    /// <summary>Shares the banner slot key with the Widget Settings view registration.</summary>
    internal static class Slots
    {
        internal const string WidgetSettings = "widget_settings_banner";
    }
}
