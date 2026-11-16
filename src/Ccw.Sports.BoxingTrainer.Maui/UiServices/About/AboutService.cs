using Ccw.Foundation.Logging.Abstractions;
using Ccw.Foundation.WhatsNew;
using Microsoft.Maui.ApplicationModel;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.About;

/// <summary>
/// Supplies the facts shown on the About tab: the installed app version, the release notes of every bundled version and the
/// publisher's page, which it opens in the system browser, so the About view model needs no direct platform API access. Version and
/// notes come from Foundation's What's new module (<see cref="IInstalledVersionSource"/>, the same version the DevConsole shows, and
/// <see cref="IWhatsNewSource"/>, the release-notes history the build pipeline bundles, newest first).
/// Missing or unreadable notes give an empty history and never throw.
/// </summary>
public sealed class AboutService(IInstalledVersionSource installedVersion, IWhatsNewSource whatsNew, IAppLogger logger)
{
    private const string LogCategory = "AboutPrivacy";

    /// <summary>Address of the publisher's (Cardio Can Wait) web page.</summary>
    public static readonly Uri PublisherUrl = new("https://cardiocanwait.com");

    /// <summary>The publisher's web address as shown to the user.</summary>
    public string PublisherHost => PublisherUrl.Host;

    /// <summary>The installed app version as shown to the user.</summary>
    public string Version => installedVersion.GetInstalledVersion();

    /// <summary>Opens the publisher's page in the system browser.</summary>
    public Task OpenPublisherPageAsync() => Launcher.OpenAsync(PublisherUrl);

    /// <summary>Reads the release notes of every bundled version, newest first; empty when none are bundled or reading fails.</summary>
    public async Task<IReadOnlyList<ReleaseNotesEntry>> GetReleaseHistoryAsync()
    {
        try
        {
            return await whatsNew.ReadEntriesAsync().ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.Log(LogCategory, ex, "Reading the release notes failed");
            return [];
        }
    }
}
