using System.Globalization;
using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Services;
using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.AppUpdate;

/// <summary>
/// Shares whether a newer version of the app exists between the "new version" pop-up and the gold Update badge in the top bar. It asks <see cref="AppUpdateService"/> (in the language the UI is in
/// now) when the app starts and each time it comes back to the foreground; the service answers from a recent copy of the release list when it has one, so this is cheap. The badge shows
/// whenever <see cref="HasUpdate"/> is true, independently of the pop-up having been dismissed. <see cref="OpenStoreAsync"/> takes the user to the store listing, for both the pop-up button and the badge.
/// </summary>
public sealed partial class AppUpdateState(AppUpdateService service) : ObservableObject
{
    /// <summary>The newest answer of the update check: the update with the notes of every version since the installed one, or null when the app is up to date or that is not known.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUpdate))]
    private AvailableUpdate? update;

    /// <summary>True while a newer version is known; the Update badge is visible exactly then.</summary>
    public bool HasUpdate => Update is not null;

    /// <summary>Checks for an update in the language of the UI and publishes the answer; returns it.</summary>
    public async Task<AvailableUpdate?> RefreshAsync(CancellationToken cancellationToken = default)
    {
        var language = (AppResources.Culture ?? CultureInfo.CurrentUICulture).Name;
        var found = await service.Handle(new GetAvailableUpdateQuery(language), cancellationToken);
        await MainThread.InvokeOnMainThreadAsync(() => Update = found);
        return found;
    }

    /// <summary>Opens the app's store listing; returns false when the store could not be opened, so the caller can tell the user.</summary>
    public Task<bool> OpenStoreAsync(CancellationToken cancellationToken = default) =>
        service.Handle(new OpenStoreListingCommand(), cancellationToken);

    /// <summary>Remembers that the pop-up was dismissed for <paramref name="version"/>; the badge is not affected.</summary>
    public void DismissPopup(AppVersion version) => service.Handle(new DismissUpdatePopupCommand(version));
}
