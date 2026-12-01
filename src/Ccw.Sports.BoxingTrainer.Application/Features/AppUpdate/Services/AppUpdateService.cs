using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Queries;
using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

namespace Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Services;

/// <summary>
/// Answers <see cref="GetAvailableUpdateQuery"/>, <see cref="OpenStoreListingCommand"/> and <see cref="DismissUpdatePopupCommand"/> for the "new version" pop-up and the Update badge. It reads the installed
/// version through <see cref="IInstalledVersionPort"/>, the released versions through <see cref="IReleaseNotesPort"/>, selects the newer ones with
/// <see cref="PureUpdateVersionSelector"/>, caps release notes at the store-reported version name when available or the highest mapped Android version code otherwise, and loads the newest <see cref="MaxReleasesLoaded"/> of them, <see cref="MaxConcurrentDownloads"/> at a time (in practice every version since the installed one). A version whose notes cannot be loaded is left out of the answer and holds an optional pop-up back until a later check loads it, while the badge and store button still work. A required minimum version overrides dismissal and remains enforced even when release notes are unavailable. Optional popup timing comes from <see cref="PureUpdatePromptPolicy"/> and the version remembered through <see cref="IUpdateDismissalPort"/>. An unreadable installed version gives no update.
/// </summary>
public sealed class AppUpdateService(
    IInstalledVersionPort installedVersion,
    IReleaseNotesPort releaseNotes,
    IStoreListingPort storeListing,
    IStoreUpdateAvailabilityPort storeAvailability,
    IUpdateDismissalPort dismissal,
    Func<RequiredAppUpdateSettings> requiredSettings)
{
    private static readonly TimeSpan RequiredReleaseNotesTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan StoreAvailabilityTimeout = TimeSpan.FromSeconds(3);

    /// <summary>
    /// A safety limit on the versions whose notes are downloaded for one answer, newest first. It is far above what a user who skipped releases has missed, so in practice the pop-up lists every
    /// version since the installed one; it only stops a wrong or hostile release list from making the app download without end.
    /// </summary>
    public const int MaxReleasesLoaded = 100;

    /// <summary>How many release files are downloaded at the same time.</summary>
    public const int MaxConcurrentDownloads = 4;

    /// <summary>Returns the available update, or null when the app is up to date or that cannot be determined.</summary>
    public async Task<AvailableUpdate?> Handle(GetAvailableUpdateQuery query, CancellationToken cancellationToken)
    {
        if (!PureAppVersion.TryParse(installedVersion.GetInstalledVersion(), out var installed))
            return null;

        var storeUpdate = await GetStoreAvailabilityAsync(cancellationToken);
        var currentRequiredSettings = requiredSettings();
        if (storeUpdate is null || !IsStoreUpdateNewerThanInstalled(storeUpdate, installed))
            return null;

        var required = ResolveRequiredVersion(storeUpdate, installed, currentRequiredSettings);
        return await LoadStoreReleaseUpdateAsync(query, storeUpdate, installed, required, cancellationToken);
    }

    private async Task<AvailableUpdate?> LoadStoreReleaseUpdateAsync(
        GetAvailableUpdateQuery query,
        StoreUpdateAvailability storeUpdate,
        AppVersion installed,
        AppVersion? required,
        CancellationToken cancellationToken)
    {
        using var requiredNotesTimeout = required is null
            ? null
            : CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        requiredNotesTimeout?.CancelAfter(RequiredReleaseNotesTimeout);
        var releaseNotesToken = requiredNotesTimeout?.Token ?? cancellationToken;

        try
        {
            var index = await releaseNotes.GetIndexAsync(query.Language, releaseNotesToken);
            if (index is null)
                return RequiredUpdate(installed, required);

            var newer = SelectStoreAvailableReleases(index.Releases, storeUpdate, installed);
            if (newer.Count == 0 && required is null)
                return null;

            using var gate = new SemaphoreSlim(MaxConcurrentDownloads);
            var isRequired = required is not null;
            var loaded = await Task.WhenAll(newer.Take(MaxReleasesLoaded).Select(release => LoadAsync(gate, index, release.Version, isRequired, releaseNotesToken)));
            var latest = newer.Count > 0 ? newer[0].Version : required!.Value;
            if (required is { } minimum && latest < minimum)
                latest = minimum;

            // The pop-up is only due when every note could be loaded: it must not show (and then remember as dismissed) a history with versions missing. The update itself, and so the badge and the
            // store button, is reported either way, and the next check tries the missing notes again.
            var complete = loaded.All(release => release is not null);
            var popupDue = isRequired || complete && PureUpdatePromptPolicy.ShouldShowPopup(latest, dismissal.GetDismissedVersion());
            return new AvailableUpdate(installed, latest, loaded.OfType<AppRelease>().ToList(), popupDue, isRequired);
        }
        catch (HttpRequestException)
        {
            return RequiredUpdate(installed, required);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return RequiredUpdate(installed, required);
        }
        catch (Exception) when (required is not null && !cancellationToken.IsCancellationRequested)
        {
            return RequiredUpdate(installed, required);
        }
    }

    private static AppVersion? ResolveRequiredVersion(StoreUpdateAvailability storeUpdate, AppVersion installed, RequiredAppUpdateSettings requiredSettings)
    {
        var isSamsung = string.Equals(storeUpdate.Store, "samsung", StringComparison.OrdinalIgnoreCase);
        var requiredName = isSamsung ? requiredSettings.SamsungRequiredVersion : requiredSettings.RequiredVersion;
        var requiredCodeName = isSamsung ? requiredSettings.SamsungRequiredVersionCode : requiredSettings.RequiredVersionCode;
        return PureAppVersion.TryParse(requiredName, out var required) && installed < required
            && StoreHasRequiredVersion(storeUpdate, required, requiredCodeName)
            ? required
            : null;
    }

    private static bool IsStoreUpdateNewerThanInstalled(StoreUpdateAvailability storeUpdate, AppVersion installed) =>
        PureAppVersion.TryParse(storeUpdate.Version, out var storeVersion)
            ? storeVersion > installed
            : storeUpdate.VersionCode is { } availableCode
                && storeUpdate.InstalledVersionCode is { } installedCode
                && availableCode > installedCode;

    private static List<ReleaseSummary> SelectStoreAvailableReleases(
        IReadOnlyList<ReleaseSummary> releases,
        StoreUpdateAvailability storeUpdate,
        AppVersion installed)
    {
        var newer = PureUpdateVersionSelector.SelectNewer(releases, installed);
        if (PureAppVersion.TryParse(storeUpdate.Version, out var availableVersion))
            return newer.Where(release => release.Version <= availableVersion).ToList();

        if (storeUpdate.VersionCode is { } availableCode)
        {
            var latestMappedVersion = releases
                .Where(release => release.AndroidVersionCode is { } code && code <= availableCode)
                .Select(release => (AppVersion?)release.Version)
                .Max();
            if (latestMappedVersion is not { } cutoff)
                return [];

            return newer
                .Where(release => release.Version <= cutoff
                    && (release.AndroidVersionCode is null || release.AndroidVersionCode <= availableCode))
                .ToList();
        }

        return [];
    }

    /// <summary>Opens the store listing; returns true when the store was opened.</summary>
    public Task<bool> Handle(OpenStoreListingCommand command, CancellationToken cancellationToken) =>
        storeListing.OpenAppListingAsync(cancellationToken);

    /// <summary>Remembers that the pop-up was dismissed for the given version.</summary>
    public void Handle(DismissUpdatePopupCommand command) => dismissal.SetDismissedVersion(command.Version);

    private async Task<AppRelease?> LoadAsync(SemaphoreSlim gate, ReleaseIndex index, AppVersion version, bool isRequired, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            return await releaseNotes.GetReleaseAsync(index, version, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception) when (isRequired && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            gate.Release();
        }
    }

    private static AvailableUpdate? RequiredUpdate(AppVersion installed, AppVersion? requiredVersion) =>
        requiredVersion is { } required ? new AvailableUpdate(installed, required, [], true, true) : null;

    private static bool StoreHasRequiredVersion(StoreUpdateAvailability available, AppVersion required, string requiredCodeName)
    {
        var hasVersion = PureAppVersion.TryParse(available.Version, out var availableVersion);
        var hasRequiredCode = long.TryParse(requiredCodeName, out var requiredCode) && requiredCode > 0;

        if (hasVersion && availableVersion < required)
            return false;

        if (hasRequiredCode && available.VersionCode is { } availableCode)
        {
            return availableCode >= requiredCode;
        }

        return hasVersion && availableVersion >= required;
    }

    private async Task<StoreUpdateAvailability?> GetStoreAvailabilityAsync(CancellationToken cancellationToken)
    {
        using var storeCheck = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        storeCheck.CancelAfter(StoreAvailabilityTimeout);
        try
        {
            return await storeAvailability.GetAvailableUpdateAsync(storeCheck.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }
}
