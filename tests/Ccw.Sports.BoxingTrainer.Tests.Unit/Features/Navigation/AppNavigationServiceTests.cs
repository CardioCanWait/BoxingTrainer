using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Navigation;

/// <summary>Pins that every navigation operation of <see cref="AppNavigationService"/> is safe before a Shell exists, as in headless and unit-test execution.</summary>
[TestFixture]
public sealed class AppNavigationServiceTests
{
    [Test]
    public void EveryOperation_WithoutAShell_CompletesInsteadOfThrowing()
    {
        IAppNavigationService sut = new AppNavigationService();

        Assert.Multiple(() =>
        {
            Assert.DoesNotThrowAsync(sut.NavigateToDevConsoleAsync);
            Assert.DoesNotThrowAsync(sut.NavigateToAboutAsync);
            Assert.DoesNotThrowAsync(sut.NavigateToReleaseHistoryAsync);
            Assert.DoesNotThrowAsync(sut.NavigateToNotificationsAsync);
            Assert.DoesNotThrowAsync(sut.NavigateToWidgetsAsync);
            Assert.DoesNotThrowAsync(sut.NavigateToTrainingSettingsAsync);
            Assert.DoesNotThrowAsync(sut.ShowPunchGuideAsync);
            Assert.DoesNotThrowAsync(() => sut.NavigateToCustomizeAsync());
            Assert.DoesNotThrowAsync(() => sut.NavigateToSummaryAsync(WorkoutPlanFixtures.Workout()));
            Assert.DoesNotThrowAsync(sut.NavigateToActiveWorkoutAsync);
            Assert.DoesNotThrowAsync(() => sut.NavigateToSurveyAsync("entry 1"));
            Assert.DoesNotThrowAsync(sut.NavigateBackAsync);
            Assert.DoesNotThrowAsync(() => sut.ShowMessageAsync("title", "message", "OK"));
            Assert.DoesNotThrow(sut.CloseFlyout);
        });
    }

    [Test]
    public void NavigateToSurvey_WithoutAnEntryId_IsRejected() =>
        Assert.Throws<ArgumentException>(() => new AppNavigationService().NavigateToSurveyAsync(" "));

    [Test]
    public void NavigateToSummary_WithoutAPlan_IsRejected() =>
        Assert.Throws<ArgumentNullException>(() => new AppNavigationService().NavigateToSummaryAsync(null!));
}
