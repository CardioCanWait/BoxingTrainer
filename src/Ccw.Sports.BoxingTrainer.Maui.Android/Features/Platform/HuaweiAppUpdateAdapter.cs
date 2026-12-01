using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

#if CCW_STORE_HUAWEI
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Com.Cardiocanwait.Starterkit.Mauihuawei;

namespace Ccw.Sports.BoxingTrainer.Maui.Android.Features.Platform;

/// <summary>
/// Queries AppGallery for the installed package's available update and returns its version code to the
/// application update service. The Java bridge invokes Huawei's SDK callback without showing store UI.
/// </summary>
internal static class HuaweiAppUpdateAdapter
{
    public static async Task<StoreUpdateAvailability?> GetAvailableUpdateAsync(
        global::Android.Content.Context context,
        long? installedVersionCode,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var completion = new TaskCompletionSource<StoreUpdateAvailability?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callback = new AppGalleryUpdateListener(completion, installedVersionCode);
        var generation = AppGalleryUpdateBridge.Check(context, callback);
        using var cancellationRegistration = cancellationToken.Register(() => AppGalleryUpdateBridge.Cancel(generation));
        return await completion.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private sealed class AppGalleryUpdateListener(
        TaskCompletionSource<StoreUpdateAvailability?> completion,
        long? installedVersionCode) : global::Java.Lang.Object, AppGalleryUpdateBridge.IListener
    {
        public void OnUpdateAvailable(string? version, long versionCode)
        {
            completion.TrySetResult(versionCode > 0 && installedVersionCode is not null && versionCode > installedVersionCode
                ? new StoreUpdateAvailability("huawei", version, versionCode, installedVersionCode)
                : null);
        }

        public void OnUnavailable() => completion.TrySetResult(null);
    }
}
#endif
