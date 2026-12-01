namespace Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

/// <summary>Represents the newest release the app's originating store makes available to this installation.</summary>
/// <param name="Store">Store identifier: <c>google</c>, <c>huawei</c>, <c>apple</c> or <c>samsung</c>.</param>
/// <param name="Version">Public semantic version name reported by the store, when available.</param>
/// <param name="VersionCode">Android store version code when the store provides one; null for Apple.</param>
/// <param name="InstalledVersionCode">Installed Android version code used to distinguish an update from the current release.</param>
public sealed record StoreUpdateAvailability(string Store, string? Version, long? VersionCode, long? InstalledVersionCode);
