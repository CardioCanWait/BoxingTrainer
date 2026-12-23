using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Customization.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Customization;

/// <summary>New customization screens begin with the weapons of the chosen sports.</summary>
[TestFixture]
public sealed class CustomizeViewModelTests
{
    [Test]
    public async Task LoadAsync_ForABoxer_SelectsDefenceOnly()
    {
        var preferences = new UserPreferencesService(new InMemoryUserPreferencesPort());
        var planning = new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator());
        var custom = new CustomWorkoutService(preferences, planning, new MutableClock(DateTimeOffset.UnixEpoch), AdaptationFixtures.Service());
        var viewModel = new CustomizeViewModel(
            custom,
            new WorkoutTexts(),
            new WorkoutLaunchService(Substitute.For<IAppNavigationService>(), new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()), Substitute.For<IAppLogger>()),
            Substitute.For<IAppNavigationService>(),
            Substitute.For<IAppLogger>());

        viewModel.IncludeKicks = false;
        viewModel.IncludeKnees = false;
        viewModel.IncludeElbows = false;
        viewModel.IncludeDefense = false;

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.That(
            new[] { viewModel.IncludeKicks, viewModel.IncludeKnees, viewModel.IncludeElbows, viewModel.IncludeDefense },
            Is.EqualTo(new[] { false, false, false, true }));
    }

    [Test]
    public async Task Defaults_CarryTheSavedWarmUpAndCoolDownChoice()
    {
        var store = new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort
        {
            Stored = Ccw.Sports.BoxingTrainer.Domain.UserData.UserPreferences.Default.WithOptionalBlocks(includeWarmUp: false, includeCoolDown: true),
        };
        var custom = new CustomWorkoutService(new UserPreferencesService(store), new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()),
            new MutableClock(DateTimeOffset.UnixEpoch), AdaptationFixtures.Service());

        var options = await custom.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Customization.Queries.GetCustomWorkoutDefaultsQuery());

        Assert.That((options.IncludeWarmUp, options.IncludeCoolDown), Is.EqualTo((false, true)));
    }

    [Test]
    public void TechniqueFamilies_StartIncluded()
    {
        var preferences = new UserPreferencesService(new InMemoryUserPreferencesPort());
        var planning = new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator());
        var custom = new CustomWorkoutService(preferences, planning, new MutableClock(DateTimeOffset.UnixEpoch), AdaptationFixtures.Service());
        var viewModel = new CustomizeViewModel(
            custom,
            new WorkoutTexts(),
            new WorkoutLaunchService(Substitute.For<IAppNavigationService>(), new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()), Substitute.For<IAppLogger>()),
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
        var custom = new CustomWorkoutService(preferences, planning, new MutableClock(DateTimeOffset.UnixEpoch), AdaptationFixtures.Service());
        return new CustomizeViewModel(
            custom,
            new WorkoutTexts(),
            new WorkoutLaunchService(Substitute.For<IAppNavigationService>(), new Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services.UserPreferencesService(new Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData.InMemoryUserPreferencesPort()), Substitute.For<IAppLogger>()),
            navigation,
            Substitute.For<IAppLogger>());
    }

    [Test]
    public async Task EditRoundLength_AppliesThePickedValue()
    {
        var navigation = Substitute.For<IAppNavigationService>();
        navigation.PickValueAsync(Arg.Any<string>(), Arg.Any<WheelPickerSpec>(), Arg.Any<int>()).Returns(Task.FromResult<int?>(150));
        var viewModel = CreateEditViewModel(navigation);
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.EditRoundLengthCommand.ExecuteAsync(null);

        Assert.That(viewModel.RoundSeconds, Is.EqualTo(150));
        Assert.That(viewModel.RoundLengthValueText, Is.EqualTo("2:30"));
        await navigation.Received(1).PickValueAsync(Arg.Any<string>(), Arg.Is<WheelPickerSpec>(s => s.IsDuration && s.Step == 10 && s.Max == 600), 180);
    }

    [Test]
    public async Task EditRounds_OffersAOneWheelPickerStartingOnTheCurrentNumber()
    {
        var navigation = Substitute.For<IAppNavigationService>();
        navigation.PickValueAsync(Arg.Any<string>(), Arg.Any<WheelPickerSpec>(), Arg.Any<int>()).Returns(Task.FromResult<int?>(9));
        var viewModel = CreateEditViewModel(navigation);
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.EditRoundsCommand.ExecuteAsync(null);

        Assert.That(viewModel.Rounds, Is.EqualTo(9));
        await navigation.Received(1).PickValueAsync(Arg.Any<string>(), Arg.Is<WheelPickerSpec>(s => !s.IsDuration && s.Secondary.Count == 0), 4);
    }

    [Test]
    public async Task EditRest_WhenCancelled_ChangesNothing()
    {
        var navigation = Substitute.For<IAppNavigationService>();
        navigation.PickValueAsync(Arg.Any<string>(), Arg.Any<WheelPickerSpec>(), Arg.Any<int>()).Returns(Task.FromResult<int?>(null));
        var viewModel = CreateEditViewModel(navigation);
        await viewModel.LoadCommand.ExecuteAsync(null);
        var before = viewModel.RestSeconds;

        await viewModel.EditRestCommand.ExecuteAsync(null);

        Assert.That(viewModel.RestSeconds, Is.EqualTo(before));
    }

    [Test]
    public async Task ChoosingTooManyLongRounds_PullsTheChangedControlBackSoTheWorkoutStillFits()
    {
        var viewModel = CreateEditViewModel(Substitute.For<IAppNavigationService>());
        await viewModel.LoadCommand.ExecuteAsync(null);

        viewModel.RoundSeconds = 600;
        viewModel.Rounds = 12;

        Assert.That(viewModel.RoundSeconds, Is.EqualTo(600), "the control that was not just changed stays");
        Assert.That(viewModel.Rounds, Is.LessThan(12));
        Assert.That(PureCustomWorkoutRequest.FitsWorkoutLimit(PureCustomWorkoutRequest.Compose(
            PureCustomWorkoutRequest.Defaults([Ccw.Sports.BoxingTrainer.Domain.Workouts.CombatSport.Boxing], Ccw.Sports.BoxingTrainer.Domain.Workouts.TrainingMode.HeavyBag, []),
            0, false, viewModel.Rounds, viewModel.RoundSeconds, viewModel.RestSeconds, true, true, true, true)), Is.True);
    }

    [Test]
    public async Task Summary_ListsTheWarmUpAndCoolDownApartFromTheRounds()
    {
        Ccw.Sports.BoxingTrainer.Maui.AppResources.Culture = System.Globalization.CultureInfo.GetCultureInfo("en");
        try
        {
            var viewModel = CreateEditViewModel(Substitute.For<IAppNavigationService>());
            await viewModel.LoadCommand.ExecuteAsync(null);

            viewModel.Rounds = 4;
            viewModel.RoundSeconds = 180;
            viewModel.RestSeconds = 60;

            Assert.That(viewModel.SummaryText, Does.StartWith("4 rounds · 15 min\nWarm-up\u00a0+").And.Contain("Cooldown\u00a0+"));
        }
        finally
        {
            Ccw.Sports.BoxingTrainer.Maui.AppResources.Culture = null;
        }
    }
}
