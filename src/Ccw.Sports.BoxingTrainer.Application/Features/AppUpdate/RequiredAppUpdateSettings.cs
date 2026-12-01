namespace Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate;

/// <summary>
/// Holds the remotely configured minimum version for <see cref="Services.AppUpdateService"/>. It is registered independently from release-notes settings so a
/// release-notes configuration error cannot disable mandatory update enforcement; empty or invalid values leave updates optional.
/// </summary>
public sealed class RequiredAppUpdateSettings
{
    /// <summary>The minimum supported app version in <c>MAJOR.MINOR.PATCH</c> form; empty disables mandatory updates.</summary>
    public string RequiredVersion { get; set; } = string.Empty;

    /// <summary>The Android version code paired with <see cref="RequiredVersion"/>; zero disables the store-code threshold.</summary>
    public string RequiredVersionCode { get; set; } = "0";

    /// <summary>The Samsung-only minimum version set after Galaxy Store publication is confirmed.</summary>
    public string SamsungRequiredVersion { get; set; } = string.Empty;

    /// <summary>The Android version code paired with <see cref="SamsungRequiredVersion"/>.</summary>
    public string SamsungRequiredVersionCode { get; set; } = "0";
}
