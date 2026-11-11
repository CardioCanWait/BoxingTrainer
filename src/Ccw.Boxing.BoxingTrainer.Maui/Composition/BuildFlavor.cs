namespace Ccw.Boxing.BoxingTrainer.Maui.Composition;

/// <summary>
/// Build-flavor names reported as telemetry user properties so analytics can be split by store
/// and ads mode. Consumed by <see cref="MauiProgram"/> when it configures Foundation telemetry.
/// Uses only the approved CCW_STORE_* / CCW_ADS_* symbols.
/// </summary>
internal static class BuildFlavor
{
    /// <summary>
    /// Environment name reported when a head does not resolve one. Explicit on purpose: a build whose environment is
    /// unknown must never be mistaken for prod in analytics.
    /// </summary>
    public const string EnvironmentUnspecified = "unspecified";

#if CCW_STORE_SAMSUNG
    public const string Store = "samsung";
#elif CCW_STORE_HUAWEI
    public const string Store = "huawei";
#elif CCW_STORE_APPLE
    public const string Store = "apple";
#else
    public const string Store = "google";
#endif

    /// <summary>
    /// True on builds whose store requires an explicit first-launch privacy policy prompt (Huawei AppGallery rule 7.5).
    /// A static readonly value rather than a constant, so branches on it in shared code compile in every flavor.
    /// </summary>
#if CCW_STORE_HUAWEI
    public static readonly bool PrivacyPolicyPromptRequired = true;
#else
    public static readonly bool PrivacyPolicyPromptRequired = false;
#endif

#if CCW_ADS_ADMOB
    public const string AdsMode = "admob";
#elif CCW_ADS_HUAWEI
    public const string AdsMode = "huawei";
#else
    public const string AdsMode = "disabled";
#endif
}
