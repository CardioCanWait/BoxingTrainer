using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.AppUpdate.ViewModels;

/// <summary>
/// View-model of the "new version" pop-up for one <see cref="AvailableUpdate"/>: the latest version, the notes of every version released since the installed one (newest first), and either the optional
/// choices or the single required update action. The generated commands only raise events; the coordinator that shows the pop-up opens the store and closes optional pop-ups, so this class stays free of navigation.
/// </summary>
public sealed partial class UpdateAvailableViewModel(AvailableUpdate update) : ObservableObject
{
    private IReadOnlyList<UpdateReleaseItem> _releases = update.Releases.Select(release => new UpdateReleaseItem(release)).ToList();

    /// <summary>Raised when the user chose to update (open the store).</summary>
    public event EventHandler? UpdateRequested;

    /// <summary>Raised when the user chose to close the pop-up without updating.</summary>
    public event EventHandler? LaterRequested;

    private string _latestVersionText = string.Format(CultureInfo.CurrentCulture, AppResources.UpdateVersionHeading, update.Latest);

    /// <summary>The "Version x.y.z" line for the latest version.</summary>
    public string LatestVersionText
    {
        get => _latestVersionText;
        private set => SetProperty(ref _latestVersionText, value);
    }

    /// <summary>True when the user must install the configured minimum version to continue.</summary>
    public bool IsRequired { get; } = update.IsRequired;

    /// <summary>True when the user may dismiss the optional update prompt.</summary>
    public bool IsOptional => !IsRequired;

    /// <summary>The warning shown when the configured minimum version is not installed.</summary>
    public string RequiredUpdateText { get; } = AppResources.RequiredUpdateMessage;

    /// <summary>The update button's grid position, spanning the row when no dismiss button is shown.</summary>
    public int UpdateButtonGridColumn => IsRequired ? 0 : 1;

    /// <summary>The update button's grid width, spanning the row when no dismiss button is shown.</summary>
    public int UpdateButtonGridColumnSpan => IsRequired ? 2 : 1;

    /// <summary>The notes of the versions released since the installed one, newest first; populated again if a later required-update check succeeds.</summary>
    public IReadOnlyList<UpdateReleaseItem> Releases
    {
        get => _releases;
        private set => SetProperty(ref _releases, value);
    }

    private AppVersion _latest = update.Latest;

    /// <summary>The newest version shown by the store-specific release notes.</summary>
    public AppVersion Latest
    {
        get => _latest;
        private set => SetProperty(ref _latest, value);
    }

    /// <summary>Refreshes the visible notes when a later check has loaded more notes for this same required update.</summary>
    internal bool RefreshReleaseNotes(AvailableUpdate refreshedUpdate)
    {
        if (!IsRequired || !refreshedUpdate.IsRequired || refreshedUpdate.Latest < Latest ||
            refreshedUpdate.Releases.Count == 0 ||
            (refreshedUpdate.Latest == Latest && refreshedUpdate.Releases.Count <= Releases.Count))
            return false;

        Latest = refreshedUpdate.Latest;
        LatestVersionText = string.Format(CultureInfo.CurrentCulture, AppResources.UpdateVersionHeading, Latest);
        Releases = refreshedUpdate.Releases.Select(release => new UpdateReleaseItem(release)).ToList();
        return true;
    }

    [RelayCommand]
    private void RequestUpdate() => UpdateRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void RequestLater() => LaterRequested?.Invoke(this, EventArgs.Empty);
}
