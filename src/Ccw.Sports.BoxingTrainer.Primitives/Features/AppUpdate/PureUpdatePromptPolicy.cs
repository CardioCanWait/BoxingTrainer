using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

/// <summary>
/// Decides whether the "new version" pop-up is shown again. The user can dismiss the pop-up; it then stays away until an even newer version is released, so a
/// dismissed version is remembered and compared with the latest one. This only concerns the pop-up: the Update badge in the top bar is shown whenever an update is
/// available, whatever was dismissed.
/// </summary>
public static class PureUpdatePromptPolicy
{
    /// <summary>True when nothing was dismissed yet or <paramref name="latest"/> is newer than the version the user dismissed last.</summary>
    public static bool ShouldShowPopup(AppVersion latest, AppVersion? dismissed) => dismissed is not { } seen || latest > seen;

}
