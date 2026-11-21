using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Customization.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Customization;

/// <summary>New customization screens begin with every technique family included.</summary>
[TestFixture]
public sealed class CustomizeViewModelTests
{
    [Test]
    public async Task LoadAsync_ResetsTechniqueFamiliesToIncluded()
    {
        var preferences = new UserPreferencesService(new InMemoryUserPreferencesPort());
        var planning = new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator());
        var custom = new CustomWorkoutService(preferences, planning, new MutableClock(DateTimeOffset.UnixEpoch));
        var viewModel = new CustomizeViewModel(
            custom,
            new WorkoutTexts(),
            new WorkoutLaunchService(Substitute.For<IAppNavigationService>()),
            new WorkoutCustomizeLauncher(Substitute.For<IAppNavigationService>()),
            Substitute.For<IAppNavigationService>(),
            Substitute.For<IAppLogger>());

        viewModel.IncludeKicks = false;
        viewModel.IncludeKnees = false;
        viewModel.IncludeElbows = false;
        viewModel.IncludeDefense = false;

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.That(
            new[] { viewModel.IncludeKicks, viewModel.IncludeKnees, viewModel.IncludeElbows, viewModel.IncludeDefense },
            Is.All.True);
    }

    [Test]
    public void TechniqueFamilies_StartIncluded()
    {
        var preferences = new UserPreferencesService(new InMemoryUserPreferencesPort());
        var planning = new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator());
        var custom = new CustomWorkoutService(preferences, planning, new MutableClock(DateTimeOffset.UnixEpoch));
        var viewModel = new CustomizeViewModel(
            custom,
            new WorkoutTexts(),
            new WorkoutLaunchService(Substitute.For<IAppNavigationService>()),
            new WorkoutCustomizeLauncher(Substitute.For<IAppNavigationService>()),
            Substitute.For<IAppNavigationService>(),
            Substitute.For<IAppLogger>());

        Assert.That(
            new[] { viewModel.IncludeKicks, viewModel.IncludeKnees, viewModel.IncludeElbows, viewModel.IncludeDefense },
            Is.All.True);
    }

    private static CustomizeViewModel CreateEditViewModel(IAppNavigationService navigation)
    {
        var preferences = new UserPreferencesService(new InMemoryUserPreferencesPort());
        var planning = new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator());
        var custom = new CustomWorkoutService(preferences, planning, new MutableClock(DateTimeOffset.UnixEpoch));
        return new CustomizeViewModel(
            custom,
            new WorkoutTexts(),
            new WorkoutLaunchService(Substitute.For<IAppNavigationService>()),
            new WorkoutCustomizeLauncher(Substitute.For<IAppNavigationService>()),
            navigation,
            Substitute.For<IAppLogger>());
    }

    [Test]
    public async Task EditRoundLength_AppliesATypedClockValueSnappedToTheGrid()
    {
        var navigation = Substitute.For<IAppNavigationService>();
        navigation.PromptTextAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns("2:34");
        var viewModel = CreateEditViewModel(navigation);
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.EditRoundLengthCommand.ExecuteAsync(null);

        Assert.That(viewModel.RoundSeconds, Is.EqualTo(150));
        Assert.That(viewModel.RoundLengthValueText, Is.EqualTo("2:30"));
    }

    [Test]
    public async Task EditRounds_ClampsATypedNumberIntoTheOfferedRange()
    {
        var navigation = Substitute.For<IAppNavigationService>();
        navigation.PromptTextAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns("99");
        var viewModel = CreateEditViewModel(navigation);
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.EditRoundsCommand.ExecuteAsync(null);

        Assert.That(viewModel.Rounds, Is.EqualTo(12));
    }

    [Test]
    public async Task EditRest_WhenCancelled_ChangesNothing()
    {
        var navigation = Substitute.For<IAppNavigationService>();
        navigation.PromptTextAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns((string?)null);
        var viewModel = CreateEditViewModel(navigation);
        await viewModel.LoadCommand.ExecuteAsync(null);
        var before = viewModel.RestSeconds;

        await viewModel.EditRestCommand.ExecuteAsync(null);

        Assert.That(viewModel.RestSeconds, Is.EqualTo(before));
        await navigation.DidNotReceive().ShowMessageAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Test]
    public async Task EditRest_WithUnreadableTextExplainsAndAsksAgain()
    {
        var navigation = Substitute.For<IAppNavigationService>();
        navigation.PromptTextAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()).Returns("abc", "0:45");
        var viewModel = CreateEditViewModel(navigation);
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.EditRestCommand.ExecuteAsync(null);

        await navigation.Received(1).ShowMessageAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
        Assert.That(viewModel.RestSeconds, Is.EqualTo(45));
    }
}
