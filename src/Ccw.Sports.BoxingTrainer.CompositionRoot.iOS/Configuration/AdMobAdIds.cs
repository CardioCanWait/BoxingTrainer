namespace Ccw.Sports.BoxingTrainer.CompositionRoot.iOS.Configuration;

/// <summary>
/// Supplies the registered iOS app identifier and environment-selected ad units.
/// BXT-14: every environment currently uses Google's sample app id and sample ad units because the AdMob account is
/// unavailable; real ids replace them once AdMob is usable again (keep this constant equal to GADApplicationIdentifier in Info.plist).
/// </summary>
internal static class AdMobAdIds
{
    internal const string AppId = "ca-app-pub-3940256099942544~1458002511";
    internal static string Interstitial => IosBuildConfiguration.GetRequiredString("CcwAdMobInterstitial");
    internal static string WidgetUnlockRewarded => IosBuildConfiguration.GetRequiredString("CcwAdMobRewarded");
    internal static string WidgetSettingsBanner => IosBuildConfiguration.GetRequiredString("CcwAdMobBanner");

    /// <summary>Shares the banner slot key with the Widget Settings view registration.</summary>
    internal static class Slots
    {
        internal const string WidgetSettings = "widget_settings_banner";
    }
}
