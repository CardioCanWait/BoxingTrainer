using Ccw.Sports.BoxingTrainer.Maui.Features.AppUpdate.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.AppUpdate.Views;
using Ccw.Foundation.Maui.Logging;
using Microsoft.Maui.Controls.PlatformConfiguration;
using MauiIos = Microsoft.Maui.Controls.PlatformConfiguration.iOS;
using IosModalPresentationStyle = Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.UIModalPresentationStyle;
using IosPage = Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.Page;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.AppUpdate;

/// <summary>
/// Decides when the "new version" pop-up is shown and what its buttons do. When the window starts or comes back to the foreground it asks <see cref="AppUpdateState"/> to check for an update; if one
/// exists and the pop-up is due (the user has not dismissed this version, see <see cref="AppUpdateState.Update"/>), it opens <see cref="UpdateAvailablePage"/> as a modal, at most once per app session
/// for optional updates and only when no other modal is on screen, after a short pause that lets startup prompts appear first. A required update keeps the modal open while the store is opened, is never
/// remembered as dismissed, uses a full-screen iOS modal to disable swipe dismissal, and is checked again after every modal pop and on activation, so it appears as soon as a modal that was in the way closes. Optional updates keep the existing dismiss behavior and startup delay. A failure is logged and never reaches the user.
/// </summary>
public sealed class UpdatePopupCoordinator(AppUpdateState state, AppLoggerService logger)
{
    private const string LogCategory = "AppUpdate";

    /// <summary>How long to wait before showing the pop-up, so prompts that appear at startup (What's new) are on screen first and the pop-up yields to them.</summary>
    public static readonly TimeSpan SettleDelay = TimeSpan.FromSeconds(2);

    private int _checking;
    private int _recheckPending;
    private bool _shown;
    private UpdateAvailablePage? _activeRequiredPage;

    /// <summary>Checks now and again each time the window is activated (the app comes to the foreground).</summary>
    public void Attach(Window window)
    {
        window.Activated += (_, _) => _ = CheckAsync(window);
        window.ModalPopped += (_, _) => _ = CheckAsync(window);
        _ = CheckAsync(window);
    }

    private async Task CheckAsync(Window window)
    {
        if (Interlocked.Exchange(ref _checking, 1) == 1)
        {
            Interlocked.Exchange(ref _recheckPending, 1);
            return;
        }

        try
        {
            var update = await state.RefreshAsync();
            await MainThread.InvokeOnMainThreadAsync(() => ProcessUpdateAsync(window, update));
        }
        catch (Exception exception)
        {
            logger.Error(LogCategory, $"Checking for an app update failed: {exception.Message}");
        }
        finally
        {
            Interlocked.Exchange(ref _checking, 0);
            if (Interlocked.Exchange(ref _recheckPending, 0) == 1)
                _ = CheckAsync(window);
        }
    }

    private async Task ProcessUpdateAsync(Window window, Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate.AvailableUpdate? update)
    {
        if (update is not { PopupDue: true })
            return;

        if (!update.IsRequired)
            await Task.Delay(SettleDelay);
        await ShowAsync(window, update);
    }

    private async Task ShowAsync(Window window, Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate.AvailableUpdate update)
    {
        if (window.Page is not { } host)
            return;

        if (_shown)
        {
            if (!update.IsRequired)
                return;

            if (_activeRequiredPage is { } activePage)
            {
                if (host.Navigation.ModalStack.Contains(activePage))
                {
                    if (activePage.BindingContext is UpdateAvailableViewModel activeViewModel)
                        activeViewModel.RefreshReleaseNotes(update);

                    return;
                }

                // ModalPopped fires after removal. Create a fresh page rather than reusing a page
                // whose native modal controller or fragment has already been detached.
                _activeRequiredPage = null;
            }

            _shown = false;
        }

        if (host.Navigation.ModalStack.Count > 0)
            return;

        var viewModel = new UpdateAvailableViewModel(update);
        var page = new UpdateAvailablePage(viewModel);
        if (viewModel.IsRequired)
            IosPage.SetModalPresentationStyle(page.On<MauiIos>(), IosModalPresentationStyle.FullScreen);
        var closed = 0;
        var requiredStoreLaunchInProgress = 0;

        // Whichever way the pop-up is left, the version is remembered as dismissed exactly once.
        bool MarkClosed()
        {
            if (Interlocked.Exchange(ref closed, 1) == 1)
                return false;

            state.DismissPopup(viewModel.Latest);
            return true;
        }

        async Task CloseAsync(bool openStore)
        {
            if (viewModel.IsRequired)
            {
                if (!openStore || Interlocked.CompareExchange(ref requiredStoreLaunchInProgress, 1, 0) != 0)
                    return;

                try
                {
                    if (!await state.OpenStoreAsync())
                        await page.DisplayAlertAsync(AppResources.UpdateButton, AppResources.UpdateStoreUnavailable, AppResources.CancelButton);
                }
                finally
                {
                    Volatile.Write(ref requiredStoreLaunchInProgress, 0);
                }

                return;
            }

            if (!MarkClosed())
                return;

            if (host.Navigation.ModalStack.LastOrDefault() == page)
                await host.Navigation.PopModalAsync();

            if (openStore && !await state.OpenStoreAsync())
                await host.DisplayAlertAsync(AppResources.UpdateButton, AppResources.UpdateStoreUnavailable, AppResources.CancelButton);
        }

        // Event handlers cannot be awaited: a failure while closing is logged here instead of escaping as an unobserved async-void exception.
        async void OnChoice(bool openStore)
        {
            try
            {
                await CloseAsync(openStore);
            }
            catch (Exception exception)
            {
                logger.Error(LogCategory, $"Closing the new version pop-up failed: {exception.Message}");
            }
        }

        viewModel.UpdateRequested += (_, _) => OnChoice(true);
        viewModel.LaterRequested += (_, _) => OnChoice(false);
        // Optional updates can be dismissed with the system back gesture.
        if (!viewModel.IsRequired)
            page.Disappearing += (_, _) => MarkClosed();

        try
        {
            await host.Navigation.PushModalAsync(page);
        }
        catch
        {
            _shown = false;
            throw;
        }

        _shown = true;
        if (viewModel.IsRequired)
            _activeRequiredPage = page;
        logger.Info(LogCategory, $"Showed the new version pop-up for {update.Latest}");
    }
}
