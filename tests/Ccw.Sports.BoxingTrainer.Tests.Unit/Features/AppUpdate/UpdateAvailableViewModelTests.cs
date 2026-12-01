using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using Ccw.Sports.BoxingTrainer.Maui.Features.AppUpdate.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.AppUpdate;

/// <summary>Verifies that optional and required update results expose the right popup actions and layout to the MAUI page.</summary>
[TestFixture]
public sealed class UpdateAvailableViewModelTests
{
    [Test]
    public void Required_updates_hide_the_later_action_and_expand_the_store_action()
    {
        var viewModel = new UpdateAvailableViewModel(Update(isRequired: true));

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.IsRequired, Is.True);
            Assert.That(viewModel.IsOptional, Is.False);
            Assert.That(viewModel.RequiredUpdateText, Is.Not.Empty);
            Assert.That(viewModel.UpdateButtonGridColumn, Is.Zero);
            Assert.That(viewModel.UpdateButtonGridColumnSpan, Is.EqualTo(2));
        });
    }

    [Test]
    public void Optional_updates_keep_the_later_action_and_the_existing_two_button_layout()
    {
        var viewModel = new UpdateAvailableViewModel(Update(isRequired: false));

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.IsRequired, Is.False);
            Assert.That(viewModel.IsOptional, Is.True);
            Assert.That(viewModel.UpdateButtonGridColumn, Is.EqualTo(1));
            Assert.That(viewModel.UpdateButtonGridColumnSpan, Is.EqualTo(1));
        });
    }

    [Test]
    public void A_required_popup_refreshes_when_store_capped_release_notes_arrive_later()
    {
        var viewModel = new UpdateAvailableViewModel(Update(isRequired: true));
        var refreshed = new AvailableUpdate(new AppVersion(1, 2, 0), new AppVersion(1, 4, 0),
            [Release(1, 3), Release(1, 4)], true, true);

        var changed = viewModel.RefreshReleaseNotes(refreshed);

        Assert.Multiple(() =>
        {
            Assert.That(changed, Is.True);
            Assert.That(viewModel.Latest, Is.EqualTo(new AppVersion(1, 4, 0)));
            Assert.That(viewModel.LatestVersionText, Does.Contain("1.4.0"));
            Assert.That(viewModel.Releases.Select(release => release.Heading), Is.EqualTo(new[]
            {
                string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResources.UpdateVersionHeading, new AppVersion(1, 3, 0)),
                string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResources.UpdateVersionHeading, new AppVersion(1, 4, 0))
            }));
        });
    }

    [Test]
    public void A_required_popup_keeps_loaded_notes_when_a_newer_release_has_no_notes()
    {
        var viewModel = new UpdateAvailableViewModel(new AvailableUpdate(new AppVersion(1, 2, 0), new AppVersion(1, 3, 0),
            [Release(1, 3)], true, true));
        var refreshed = new AvailableUpdate(new AppVersion(1, 2, 0), new AppVersion(1, 4, 0), [], true, true);

        var changed = viewModel.RefreshReleaseNotes(refreshed);

        Assert.Multiple(() =>
        {
            Assert.That(changed, Is.False);
            Assert.That(viewModel.Latest, Is.EqualTo(new AppVersion(1, 3, 0)));
            Assert.That(viewModel.Releases.Select(release => release.Heading), Is.EqualTo(new[]
            {
                string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResources.UpdateVersionHeading, new AppVersion(1, 3, 0))
            }));
        });
    }

    private static AvailableUpdate Update(bool isRequired) =>
        new(new AppVersion(1, 2, 0), new AppVersion(1, 3, 0), [], true, isRequired);

    private static AppRelease Release(int major, int minor) =>
        new(new AppVersion(major, minor, 0), new DateOnly(2026, 1, 1), $"Release {major}.{minor}", [new ParagraphBlock("Notes")]);
}
