using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.AppUpdate;

/// <summary>Verifies the rules for the remotely configured site address and app name, and the base address built from them.</summary>
[TestFixture]
public sealed class PureReleaseNotesAddressTests
{
    [TestCase("https://notes.example/", "app-ccw", "https://notes.example/apps/app-ccw/")]
    [TestCase("https://notes.example", "boxing-trainer", "https://notes.example/apps/boxing-trainer/")]
    [TestCase("  https://notes.example/v1/  ", "app2", "https://notes.example/v1/apps/app2/")]
    public void An_acceptable_configuration_gives_the_apps_folder(string baseUrl, string appId, string expected)
    {
        Assert.Multiple(() =>
        {
            Assert.That(PureReleaseNotesAddress.Problem(baseUrl, appId), Is.Null);
            Assert.That(PureReleaseNotesAddress.BaseAddress(baseUrl, appId), Is.EqualTo(new Uri(expected)));
        });
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void A_blank_site_means_the_feature_is_off_without_a_problem(string? baseUrl)
    {
        Assert.Multiple(() =>
        {
            Assert.That(PureReleaseNotesAddress.Problem(baseUrl, "my-app"), Is.Null);
            Assert.That(PureReleaseNotesAddress.BaseAddress(baseUrl, "my-app"), Is.Null);
        });
    }

    [TestCase("http://notes.example/")]
    [TestCase("notes.example")]
    [TestCase("https://user:pw@notes.example/")]
    [TestCase("https://notes.example/?x=1")]
    [TestCase("https://notes.example/#frag")]
    public void An_unacceptable_site_is_a_problem_and_gives_no_address(string baseUrl)
    {
        Assert.Multiple(() =>
        {
            Assert.That(PureReleaseNotesAddress.Problem(baseUrl, "my-app"), Is.Not.Null);
            Assert.That(PureReleaseNotesAddress.BaseAddress(baseUrl, "my-app"), Is.Null);
        });
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("My-App")]
    [TestCase("my_app")]
    [TestCase("my--app")]
    [TestCase("-my-app")]
    [TestCase("my-app-")]
    [TestCase("my app")]
    [TestCase("../x")]
    [TestCase("a/b")]
    public void An_app_name_that_is_not_a_kebab_case_folder_is_a_problem(string? appId)
    {
        Assert.Multiple(() =>
        {
            Assert.That(PureReleaseNotesAddress.Problem("https://notes.example/", appId), Is.Not.Null);
            Assert.That(PureReleaseNotesAddress.BaseAddress("https://notes.example/", appId), Is.Null);
        });
    }

    [TestCase("https://notes.example/apps/boxing-trainer/", "boxing-trainer")]
    [TestCase("https://notes.example/v1/apps/app-ccw/", "app-ccw")]
    [TestCase("https://notes.example/apps/boxing-trainer", "boxing-trainer")]
    [TestCase("https://notes.example/", null)]
    [TestCase("https://notes.example/boxing-trainer/", null)]
    public void The_app_name_is_read_back_from_the_base_address(string address, string? expected)
    {
        Assert.That(PureReleaseNotesAddress.AppIdOf(new Uri(address)), Is.EqualTo(expected));
    }

    [TestCase("WorkoutTracker", "workout-tracker")]
    [TestCase("BoxingTrainer", "boxing-trainer")]
    [TestCase("Tracker", "tracker")]
    [TestCase("MyAPIClient", "my-api-client")]
    [TestCase("APITracker", "api-tracker")]
    [TestCase("TrackerAPI", "tracker-api")]
    [TestCase("BoxingTrainer2", "boxing-trainer2")]
    [TestCase("", "")]
    [TestCase(null, "")]
    public void The_app_folder_name_is_the_kebab_case_form_of_the_app_key(string? appKey, string expected)
    {
        Assert.That(PureReleaseNotesAddress.AppIdFromAppKey(appKey), Is.EqualTo(expected));
        if (expected.Length > 0)
            Assert.That(PureReleaseNotesAddress.Problem("https://notes.example/", expected), Is.Null);
    }
}
