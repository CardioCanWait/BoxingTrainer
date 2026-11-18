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
            Substitute.For<IAppLogger>());

        Assert.That(
            new[] { viewModel.IncludeKicks, viewModel.IncludeKnees, viewModel.IncludeElbows, viewModel.IncludeDefense },
            Is.All.True);
    }
}
