using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

/// <summary>
/// Picks, from the versions the release notes service lists, those released after the installed version. The update pop-up shows the notes of all of them,
/// and the first one is the version the store offers. The same version listed twice is kept once.
/// </summary>
public static class PureUpdateVersionSelector
{
    /// <summary>Returns the listed versions newer than <paramref name="installed"/>, newest first; empty when the app is up to date.</summary>
    public static IReadOnlyList<ReleaseSummary> SelectNewer(IEnumerable<ReleaseSummary> released, AppVersion installed) =>
        released
            .Where(release => release.Version > installed)
            .GroupBy(release => release.Version)
            .Select(group => group.First())
            .OrderByDescending(release => release.Version)
            .ToList();
}
