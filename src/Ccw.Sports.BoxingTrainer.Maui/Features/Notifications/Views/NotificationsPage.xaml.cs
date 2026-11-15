using Ccw.Sports.BoxingTrainer.Maui.Features.Notifications.ViewModels;
using Microsoft.Maui.ApplicationModel;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Notifications.Views;

/// <summary>
/// Displays the app's notification permission and sample rule toggle.
/// It delegates loading and changes to its application-service-backed view model.
/// </summary>
public partial class NotificationsPage : ContentPage
{
    private readonly NotificationsViewModel _viewModel;

    /// <summary>Creates the notifications settings page with its app-facing view model.</summary>
    public NotificationsPage(NotificationsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    private async void OnSampleRuleToggled(object? sender, ToggledEventArgs eventArgs)
    {
        if (BindingContext is NotificationsViewModel viewModel && viewModel.IsSampleRuleEnabled != eventArgs.Value)
            await viewModel.SetSampleEnabledCommand.ExecuteAsync(eventArgs.Value);
    }

    private void OnOpenNotificationSettingsClicked(object? sender, EventArgs eventArgs) => AppInfo.ShowSettingsUI();
}
