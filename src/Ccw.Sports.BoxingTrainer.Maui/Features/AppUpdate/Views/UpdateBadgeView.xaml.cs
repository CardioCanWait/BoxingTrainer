using Ccw.Sports.BoxingTrainer.Maui.UiServices.AppUpdate;
using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.AppUpdate.Views;

/// <summary>
/// The gold "Update" badge of the top bar, placed right after the hamburger menu in the <c>Shell.TitleView</c> of the main pages. It takes the shared <see cref="AppUpdateState"/> from the container once it is attached
/// to a handler (replacing the binding context it would otherwise inherit from the page), is visible exactly while a newer version exists, and opens the store when tapped, so a user who dismissed the pop-up can
/// still always find the update. When the store cannot be opened it says so.
/// </summary>
public partial class UpdateBadgeView : ContentView
{
    private bool _isOpening;

    public UpdateBadgeView() => InitializeComponent();

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (Handler?.MauiContext?.Services is { } services && BindingContext is not AppUpdateState)
            BindingContext = services.GetRequiredService<AppUpdateState>();
    }

    private async void OnTapped(object? sender, TappedEventArgs args)
    {
        if (_isOpening || BindingContext is not AppUpdateState state)
            return;

        _isOpening = true;
        try
        {
            if (!await state.OpenStoreAsync() && Window?.Page is { } page)
                await page.DisplayAlertAsync(AppResources.UpdateButton, AppResources.UpdateStoreUnavailable, AppResources.CancelButton);
        }
        finally
        {
            _isOpening = false;
        }
    }
}
