using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using global::Android.Content.PM;
#if CCW_STORE_GOOGLE
using Xamarin.Google.Android.Play.Core.AppUpdate;
using Xamarin.Google.Android.Play.Core.AppUpdate.Install.Model;
using PlayTask = global::Android.Gms.Tasks.Task;
using PlayCompleteListener = global::Android.Gms.Tasks.IOnCompleteListener;
#endif

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Platform;

/// <summary>
/// Checks whether the Android app's originating store offers a newer release. Google Play uses Play Core's
/// per-install update result, AppGallery uses Huawei's App Service update API, and Samsung uses the operator
/// confirmed version retained in Remote Config because Galaxy Store has no in-app update query API.
/// </summary>
public sealed class AndroidStoreUpdateAvailabilityAdapter(
    string flavorStore,
    Func<(string Version, string VersionCode)> samsungRequiredVersion) : IStoreUpdateAvailabilityPort
{
    /// <inheritdoc />
    public async Task<StoreUpdateAvailability?> GetAvailableUpdateAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var context = global::Android.App.Application.Context;
        var packageName = context.PackageName;
        var packageManager = context.PackageManager;
        var installer = AndroidStoreListingAdapter.ReadInstaller(packageManager, packageName);
        var store = PureStoreListingPlan.StoreFromInstaller(installer) ?? flavorStore;

        var installedVersionCode = ReadInstalledVersionCode(packageManager, packageName);
        if (string.Equals(store, "samsung", StringComparison.OrdinalIgnoreCase))
            return SamsungAvailability(installedVersionCode);

#if CCW_STORE_GOOGLE
        if (string.Equals(store, "google", StringComparison.OrdinalIgnoreCase))
            return await GoogleAvailabilityAsync(context, installedVersionCode, cancellationToken);
#endif
#if CCW_STORE_HUAWEI
        if (string.Equals(store, "huawei", StringComparison.OrdinalIgnoreCase))
            return await HuaweiAvailabilityAsync(context, installedVersionCode, cancellationToken);
#endif
        return null;
    }

    private StoreUpdateAvailability? SamsungAvailability(long? installedVersionCode)
    {
        var settings = samsungRequiredVersion();
        return PureSamsungUpdateAvailability.Create(settings.Version, settings.VersionCode, installedVersionCode);
    }

    private static long? ReadInstalledVersionCode(PackageManager? packageManager, string? packageName)
    {
        if (packageManager is null || string.IsNullOrWhiteSpace(packageName))
            return null;
        try
        {
            var packageInfo = packageManager.GetPackageInfo(packageName, PackageInfoFlags.MetaData);
            if (packageInfo is null)
                return null;
            return OperatingSystem.IsAndroidVersionAtLeast(28) ? packageInfo.LongVersionCode : packageInfo.VersionCode;
        }
        catch (PackageManager.NameNotFoundException)
        {
            return null;
        }
    }

#if CCW_STORE_GOOGLE
    private static async Task<StoreUpdateAvailability?> GoogleAvailabilityAsync(
        global::Android.Content.Context context,
        long? installedVersionCode,
        CancellationToken cancellationToken)
    {
        var manager = AppUpdateManagerFactory.Create(context);
        var task = manager.GetAppUpdateInfo();
        var info = await AwaitTaskAsync(task, cancellationToken);
        if (info is null || info.UpdateAvailability() != UpdateAvailability.UpdateAvailable)
            return null;

        var availableVersionCode = info.AvailableVersionCode();
        if (availableVersionCode <= 0 || installedVersionCode is null || availableVersionCode <= installedVersionCode)
            return null;

        return new StoreUpdateAvailability("google", null, availableVersionCode, installedVersionCode);
    }

    private static Task<AppUpdateInfo?> AwaitTaskAsync(PlayTask task, CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource<AppUpdateInfo?>(TaskCreationOptions.RunContinuationsAsynchronously);
        task.AddOnCompleteListener(new AppUpdateCompleteListener(completion));
        return completion.Task.WaitAsync(cancellationToken);
    }

    private sealed class AppUpdateCompleteListener(TaskCompletionSource<AppUpdateInfo?> completion)
        : Java.Lang.Object, PlayCompleteListener
    {
        public void OnComplete(PlayTask task)
        {
            if (task.IsSuccessful && task.Result is AppUpdateInfo info)
            {
                completion.TrySetResult(info);
                return;
            }

            var message = task.Exception?.Message ?? "Google Play did not return update information.";
            completion.TrySetException(new InvalidOperationException(message));
        }
    }
#endif

#if CCW_STORE_HUAWEI
    private static Task<StoreUpdateAvailability?> HuaweiAvailabilityAsync(
        global::Android.Content.Context context,
        long? installedVersionCode,
        CancellationToken cancellationToken) =>
        HuaweiAppUpdateAdapter.GetAvailableUpdateAsync(context, installedVersionCode, cancellationToken);
#endif
}
