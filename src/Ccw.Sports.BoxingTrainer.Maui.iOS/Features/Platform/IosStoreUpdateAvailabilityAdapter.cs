using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using System.Net.Http.Headers;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using StoreKit;

namespace Ccw.Sports.BoxingTrainer.Maui.iOS.Features.Platform;

/// <summary>
/// Checks Apple's public App Store listing for the app's current storefront and reports its published version to
/// the application update service. Listing navigation is handled by the shared configured-link adapter.
/// </summary>
public sealed class IosStoreUpdateAvailabilityAdapter : IStoreUpdateAvailabilityPort
{
    private readonly HttpClient _httpClient = new(new System.Net.Http.NSUrlSessionHandler { DisableCaching = true })
    {
        Timeout = TimeSpan.FromSeconds(2)
    };

    /// <inheritdoc />
    public async Task<StoreUpdateAvailability?> GetAvailableUpdateAsync(CancellationToken cancellationToken = default)
    {
        var bundleId = global::Foundation.NSBundle.MainBundle.BundleIdentifier;
        var country = await Task.Run(GetStorefrontCountry, cancellationToken);
        if (string.IsNullOrWhiteSpace(bundleId) || string.IsNullOrWhiteSpace(country))
            return null;

        var version = await LookupAsync(bundleId, country, cancellationToken);
        return string.IsNullOrWhiteSpace(version) ? null : new StoreUpdateAvailability("apple", version, null, null);
    }

    private async Task<string?> LookupAsync(string bundleId, string country, CancellationToken cancellationToken)
    {
        var uri = PureAppStoreLookup.BuildLookupUri(bundleId, country, Guid.NewGuid().ToString("N"));
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true, NoStore = true };
        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        return PureAppStoreLookup.ParseVersion(responseJson, bundleId);
    }

    private static string? GetStorefrontCountry()
    {
        // The .NET iOS SDK exposes StoreKit 1's storefront on the payment queue. Do not use
        // SKCloudServiceController here: that API belongs to Apple Music, not the App Store.
#pragma warning disable CA1422
        return PureAppStoreLookup.ToCountryCode(SKPaymentQueue.DefaultQueue.Storefront?.CountryCode?.ToString());
#pragma warning restore CA1422
    }
}
