using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

namespace Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate;

/// <summary>
/// The release-notes settings for the "new version" feature, remotely tunable through the <c>AppUpdate</c> Remote Config section and applied on the next launch. They default to the
/// deployed values so that platforms without Remote Config work too; an empty <see cref="BaseUrl"/> means "not configured" and switches the feature off silently. The address
/// is checked with the same rules as the other static services; <see cref="AppId"/> must be the kebab-case app name that names the app's folder in the release notes site.
/// </summary>
public sealed class AppUpdateSettings
{
    /// <summary>The deployed release notes site, used until Remote Config provides a value.</summary>
    public const string DefaultBaseUrl = "https://cardiocanwait-releasenotes.pages.dev/";

    /// <summary>
    /// The folder name of this app in the release notes site, keyed by the app's identity: the kebab-case form of the app key (<c>BoxingTrainer</c> here, which the StarterKit bootstrap replaces with the
    /// real app key, so <c>WorkoutTracker</c> becomes <c>workout-tracker</c>).
    /// </summary>
    public static readonly string DefaultAppId = PureReleaseNotesAddress.AppIdFromAppKey("BoxingTrainer");

    /// <summary>The https address of the release notes site; empty when none is configured. Defaults to <see cref="DefaultBaseUrl"/>.</summary>
    public string BaseUrl { get; set; } = DefaultBaseUrl;

    /// <summary>The app's folder name (<c>apps/&lt;AppId&gt;/</c>) in the release notes site. Defaults to <see cref="DefaultAppId"/>.</summary>
    public string AppId { get; set; } = DefaultAppId;

    /// <summary>The numeric App Store id of the app (digits only, as in <c>apps.apple.com/app/id&lt;number&gt;</c>); empty until the app is listed, which keeps the Update button of the iOS build from opening anything.</summary>
    public string AppleAppId { get; set; } = string.Empty;

    /// <summary>The AppGallery Connect app id of the app (optional); lets Huawei devices without AppGallery open the public web page.</summary>
    public string AppGalleryAppId { get; set; } = string.Empty;
}
