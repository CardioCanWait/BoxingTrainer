namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Diagnostics;

/// <summary>
/// Builds the user properties attached to every telemetry event so analytics can be split by store, ads mode and
/// build environment. Exists to keep the key names and the mapping in one deterministic, unit-tested place instead of
/// scattered across heads; the MAUI head supplies the values (compile-time store/ads flavor, runtime environment name
/// from the Android resource selected by <c>CcwEnvironment</c>) and passes the result to Foundation's telemetry options.
/// </summary>
public static class PureTelemetryUserProperties
{
    /// <summary>Key of the store flavor property (google, samsung, huawei, apple).</summary>
    public const string StoreFlavorKey = "store_flavor";

    /// <summary>Key of the ads mode property (admob, huawei, disabled).</summary>
    public const string AdsModeKey = "ads_mode";

    /// <summary>Key of the build environment property (dev, prod, or unspecified when a head does not resolve one).</summary>
    public const string EnvironmentKey = "environment";

    /// <summary>Creates the user-property set; every value must be a non-blank, explicit name.</summary>
    public static Dictionary<string, string> Create(string storeFlavor, string adsMode, string environment)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storeFlavor);
        ArgumentException.ThrowIfNullOrWhiteSpace(adsMode);
        ArgumentException.ThrowIfNullOrWhiteSpace(environment);

        return new Dictionary<string, string>
        {
            [StoreFlavorKey] = storeFlavor,
            [AdsModeKey] = adsMode,
            [EnvironmentKey] = environment,
        };
    }
}
