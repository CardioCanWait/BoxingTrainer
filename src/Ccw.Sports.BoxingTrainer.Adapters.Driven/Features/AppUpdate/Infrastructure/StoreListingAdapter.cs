using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using Microsoft.Maui.ApplicationModel;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.AppUpdate.Infrastructure;

/// <summary>
/// Takes the user to the app's Apple App Store listing for <see cref="IStoreListingPort"/>. The links come from <see cref="PureStoreListingLinks"/> and the App Store id it was created with;
/// they are tried in order (the native App Store link first, then the public web page) and the first one the platform opens wins. When no link can be built (for example the App Store id is not
/// known yet) or none opens, it returns false instead of throwing.
/// </summary>
public sealed class StoreListingAdapter(string? appleAppId) : IStoreListingPort
{
    /// <inheritdoc />
    public async Task<bool> OpenAppListingAsync(CancellationToken cancellationToken = default)
    {
        foreach (var link in PureStoreListingLinks.Build("apple", null, appleAppId, null))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (await Launcher.Default.OpenAsync(link))
                    return true;
            }
            catch (Exception ex) when (ex is FeatureNotSupportedException or FeatureNotEnabledException or PermissionException or InvalidOperationException)
            {
                // This link cannot be handled on this device (no store app, no browser): try the next one.
            }
        }

        return false;
    }
}
