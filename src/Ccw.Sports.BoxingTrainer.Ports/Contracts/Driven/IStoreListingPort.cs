namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>
/// External boundary to the app store the app was installed from (Google Play, Galaxy Store, AppGallery or the App Store, selected by the store flavor of the build).
/// It takes the user to the app's own listing, where the update can be downloaded. Implementations never throw because the store is missing or refuses to open;
/// they return false and the caller decides what to tell the user. Only cancellation surfaces as an exception.
/// </summary>
public interface IStoreListingPort
{
    /// <summary>Opens the app's listing in the store; returns true when the store was opened, false when it could not be.</summary>
    Task<bool> OpenAppListingAsync(CancellationToken cancellationToken = default);
}
