using Microsoft.Maui.ApplicationModel;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.About;

/// <summary>
/// Supplies the facts shown on the About tab (the installed app version and the publisher's page) and opens that page in the
/// system browser, so the About view model needs no direct platform API access.
/// </summary>
public sealed class AboutService
{
    /// <summary>Address of the publisher's (Cardio Can Wait) web page.</summary>
    public static readonly Uri PublisherUrl = new("https://cardiocanwait.com");

    /// <summary>The installed app version as shown to the user.</summary>
    public string Version => AppInfo.Current.VersionString;

    /// <summary>Opens the publisher's page in the system browser.</summary>
    public Task OpenPublisherPageAsync() => Launcher.OpenAsync(PublisherUrl);
}
