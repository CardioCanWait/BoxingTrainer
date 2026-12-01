using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using global::Android.Content;
using global::Android.Content.PM;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Platform;

/// <summary>
/// Opens the app's listing in the Android store it was installed from, for <see cref="IStoreListingPort"/>. It reads the installing package from the platform (<c>getInstallSourceInfo</c> on Android 11 and
/// later, <c>getInstallerPackageName</c> before), lets <see cref="PureStoreListingPlan"/> decide which links to try (the installer's store first, then the store of the build flavor) and starts the first one
/// whose store app accepts it. Each link is an explicit intent to one store app, so no chooser appears. A store app that is missing, does not handle the link or refuses it is skipped; when nothing opens it returns false instead of throwing. This is the only place that touches the
/// platform for the Update button on Android; which store and which link is decided by the pure plan.
/// </summary>
public sealed class AndroidStoreListingAdapter(string flavorStore, string? appGalleryAppId) : IStoreListingPort
{
    /// <inheritdoc />
    public Task<bool> OpenAppListingAsync(CancellationToken cancellationToken = default)
    {
        var context = global::Android.App.Application.Context;
        var packageName = context.PackageName;
        var installer = ReadInstaller(context.PackageManager, packageName);

        foreach (var link in PureStoreListingPlan.BuildAndroid(installer, flavorStore, packageName, appGalleryAppId))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                // OriginalString: Uri.ToString() would rewrite market://details?id=x to market://details/?id=x.
                var intent = new Intent(Intent.ActionView, global::Android.Net.Uri.Parse(link.Link.OriginalString));
                intent.AddFlags(ActivityFlags.NewTask);
                if (link.StorePackage is { } storePackage)
                    intent.SetPackage(storePackage);

                context.StartActivity(intent);
                return Task.FromResult(true);
            }
            catch (Exception exception) when (exception is ActivityNotFoundException or global::Java.Lang.SecurityException)
            {
                // That store app is not installed, does not handle this link, or does not let other apps open it: try the next way.
            }
        }

        return Task.FromResult(false);
    }

    internal static string? ReadInstaller(PackageManager? packageManager, string? packageName)
    {
        if (packageManager is null || packageName is null)
            return null;

        try
        {
            return OperatingSystem.IsAndroidVersionAtLeast(30)
                ? packageManager.GetInstallSourceInfo(packageName).InstallingPackageName
                : packageManager.GetInstallerPackageName(packageName);
        }
        catch (PackageManager.NameNotFoundException)
        {
            return null;
        }
    }
}
