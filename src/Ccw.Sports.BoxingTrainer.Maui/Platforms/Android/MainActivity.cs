using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Ccw.Foundation;
using Ccw.Foundation.Logging;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.UserPromptCoordination;
using Microsoft.Maui;

namespace Ccw.Sports.BoxingTrainer.Maui
{
    /// <summary>
    /// Android entry activity that uses MAUI startup and Back dispatch, forwards app-open
    /// actions through shared startup coordination, suppresses synthetic ad-return visits, and
    /// records launch diagnostics through Foundation logging.
    /// </summary>
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                               ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
#if !CCW_STORE_HUAWEI
    // Shiny presentation uses an implicit notification action. Huawei uses explicit native launch intents.
    [IntentFilter(new[] { Shiny.ShinyNotificationIntents.NotificationClickAction }, Categories = new[] { Intent.CategoryDefault })]
#endif
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            var logger = AndroidServiceLookup.GetService<IAppLogger>(IPlatformApplication.Current?.Services);
            logger?.Info(LogCategories.Lifecycle, "MainActivity.OnCreate");
        }

        protected override void OnResume()
        {
            base.OnResume();
            _ = RunActivationAsync(null);
        }

        protected override void OnPause()
        {
            AndroidServiceLookup.GetService<AppActivationCoordinator>(IPlatformApplication.Current?.Services)?.Pause();
            base.OnPause();
        }

        protected override void OnNewIntent(Intent? intent)
        {
            base.OnNewIntent(intent);
            // Stub: consuming apps can handle deep-link / notification intent routing here.
            _ = RunActivationAsync(UserAction.AppOpened);
        }

        private async Task RunActivationAsync(UserAction? action)
        {
            var services = IPlatformApplication.Current?.Services;
            var logger = AndroidServiceLookup.GetService<IAppLogger>(services);
            var activation = AndroidServiceLookup.GetService<AppActivationCoordinator>(services);
            if (activation is null)
            {
                logger?.Warn(LogCategories.Lifecycle, "Activation unavailable: coordinator not registered");
                return;
            }
            try
            {
                if (action is { } explicitAction)
                {
                    logger?.Info(LogCategories.Lifecycle, $"Explicit activation: {explicitAction}");
                    await activation.ActivateAsync(explicitAction);
                }
                else
                    await activation.ResumeAsync();
            }
            catch (Exception ex)
            {
                logger?.Error(LogCategories.Lifecycle, "Activation failed", ex);
            }
        }
    }
}
