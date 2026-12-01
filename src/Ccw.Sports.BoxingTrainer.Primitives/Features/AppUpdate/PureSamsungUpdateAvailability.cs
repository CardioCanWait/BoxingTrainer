using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

/// <summary>Creates Samsung availability only when the operator-configured version name and Android version code form a valid enabled pair.</summary>
public static class PureSamsungUpdateAvailability
{
    /// <summary>Returns null for a cleared, invalid, or incomplete pair; otherwise returns the configured Samsung release.</summary>
    public static StoreUpdateAvailability? Create(string? versionText, string? versionCodeText, long? installedVersionCode)
    {
        if (!PureAppVersion.TryParse(versionText, out var version)
            || version == new AppVersion(0, 0, 0)
            || !long.TryParse(versionCodeText, out var versionCode)
            || versionCode <= 0)
            return null;

        return new StoreUpdateAvailability("samsung", versionText, versionCode, installedVersionCode);
    }
}
