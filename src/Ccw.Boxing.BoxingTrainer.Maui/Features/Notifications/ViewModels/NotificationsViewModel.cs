using Ccw.Boxing.BoxingTrainer.Application.Features.Notifications.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.Notifications.Queries;
using Ccw.Boxing.BoxingTrainer.Application.Features.Notifications.Services;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.Logging;
using Ccw.Foundation.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Notifications.ViewModels;

/// <summary>
/// Loads notification permission and sample-rule state for the settings page and submits user toggles through application services.
/// It translates Foundation permission states into localized resource messages without exposing Foundation services to the view.
/// </summary>
public partial class NotificationsViewModel(
    NotificationStatusService statusService,
    NotificationRulesService rulesService,
    IAppLogger logger) : ObservableObject
{
    [ObservableProperty]
    private bool isSampleRuleEnabled;

    [ObservableProperty]
    private string permissionMessage = string.Empty;

    [ObservableProperty]
    private bool isSettingsButtonVisible;

    [ObservableProperty]
    private bool isPermissionWarning;

    [ObservableProperty]
    private bool isEmptyStateVisible = true;

    /// <summary>Loads the current rule and permission state without prompting for permission.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            IsSampleRuleEnabled = await statusService.Handle(new GetSampleNotificationRuleEnabledQuery(), CancellationToken.None);
            var permission = await statusService.Handle(new GetNotificationPermissionQuery(), CancellationToken.None);
            IsEmptyStateVisible = !IsSampleRuleEnabled;
            SetPermissionStatus(permission);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategories.Notifications, "Loading notification settings failed.", exception);
            PermissionMessage = AppResources.NotificationPermissionUnavailable;
            IsSettingsButtonVisible = false;
            IsPermissionWarning = true;
        }
    }

    /// <summary>Persists a sample-rule toggle and refreshes the permission message after any first-use prompt.</summary>
    [RelayCommand]
    private async Task SetSampleEnabledAsync(bool enabled)
    {
        try
        {
            var status = await rulesService.Handle(new SetSampleNotificationRuleEnabledCommand(enabled), CancellationToken.None);
            IsSampleRuleEnabled = enabled;
            IsEmptyStateVisible = !enabled;
            SetPermissionStatus(status);
        }
        catch (Exception exception)
        {
            logger.Error(LogCategories.Notifications, "Changing notification settings failed.", exception);
            IsSampleRuleEnabled = enabled;
            IsSampleRuleEnabled = !enabled;
            await LoadAsync();
        }
    }

    private void SetPermissionStatus(NotificationPermissionStatus permission)
    {
        PermissionMessage = permission switch
        {
            NotificationPermissionStatus.Granted => AppResources.NotificationPermissionGranted,
            NotificationPermissionStatus.NotDetermined => AppResources.NotificationPermissionNotDetermined,
            NotificationPermissionStatus.Denied => AppResources.NotificationPermissionDenied,
            _ => AppResources.NotificationPermissionUnavailable,
        };
        IsSettingsButtonVisible = permission == NotificationPermissionStatus.Denied;
        IsPermissionWarning = permission is NotificationPermissionStatus.Denied or NotificationPermissionStatus.Unavailable;
    }
}
