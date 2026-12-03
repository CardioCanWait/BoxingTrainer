using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using NSubstitute;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>Builds the real hand-off services behind the start buttons over empty in-memory preferences, so screen tests only name what they watch.</summary>
internal static class TestStartWorkout
{
    public static (WorkoutLaunchService Launcher, StartWorkoutSheetService Sheet) Create(IAppNavigationService navigation)
    {
        var launcher = new WorkoutLaunchService(navigation, new UserPreferencesService(new InMemoryUserPreferencesPort()), Substitute.For<IAppLogger>());
        var sheet = new StartWorkoutSheetService(
            navigation, launcher, new UserPreferencesService(new InMemoryUserPreferencesPort()), new WorkoutTexts(), Substitute.For<IAppLogger>());
        return (launcher, sheet);
    }
}
