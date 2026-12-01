using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.AppUpdate;

/// <summary>
/// Verifies which listed versions count as "released since the installed one" (newest first, none when up to date, duplicates once) and when the pop-up comes
/// back after the user dismissed it.
/// </summary>
[TestFixture]
public sealed class PureUpdateSelectionTests
{
    private static ReleaseSummary Release(int major, int minor, int patch) => new(new AppVersion(major, minor, patch), new DateOnly(2026, 1, 1));

    [Test]
    public void Only_versions_newer_than_the_installed_one_are_selected_newest_first()
    {
        var listed = new[] { Release(1, 0, 0), Release(1, 10, 0), Release(1, 2, 0), Release(1, 9, 5) };

        var newer = PureUpdateVersionSelector.SelectNewer(listed, new AppVersion(1, 2, 0));

        Assert.That(newer.Select(release => release.Version.ToString()), Is.EqualTo(new[] { "1.10.0", "1.9.5" }));
    }

    [Test]
    public void An_up_to_date_app_gets_nothing()
    {
        var listed = new[] { Release(1, 0, 0), Release(1, 2, 0) };

        Assert.That(PureUpdateVersionSelector.SelectNewer(listed, new AppVersion(1, 2, 0)), Is.Empty);
        Assert.That(PureUpdateVersionSelector.SelectNewer(listed, new AppVersion(2, 0, 0)), Is.Empty, "a build newer than any listed version is not behind");
    }

    [Test]
    public void A_version_listed_twice_is_kept_once()
    {
        var newer = PureUpdateVersionSelector.SelectNewer([Release(1, 3, 0), Release(1, 3, 0)], new AppVersion(1, 0, 0));

        Assert.That(newer, Has.Count.EqualTo(1));
    }

    [Test]
    public void The_popup_shows_until_dismissed_and_returns_only_for_a_newer_version()
    {
        var latest = new AppVersion(1, 5, 0);

        Assert.Multiple(() =>
        {
            Assert.That(PureUpdatePromptPolicy.ShouldShowPopup(latest, null), Is.True, "never dismissed");
            Assert.That(PureUpdatePromptPolicy.ShouldShowPopup(latest, new AppVersion(1, 4, 0)), Is.True, "an older version was dismissed");
            Assert.That(PureUpdatePromptPolicy.ShouldShowPopup(latest, latest), Is.False, "this very version was dismissed");
            Assert.That(PureUpdatePromptPolicy.ShouldShowPopup(latest, new AppVersion(1, 6, 0)), Is.False, "a newer version was dismissed");
        });
    }

}
