using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;

/// <summary>
/// View model of the interim workout destination: it shows which workout was started through <see cref="WorkoutLaunchService"/>. The guided workout
/// screen that drives the execution engine replaces this destination in a later story; every start button already goes through the same hand-off.
/// </summary>
public partial class ActiveWorkoutViewModel(WorkoutLaunchService launcher, WorkoutTexts texts) : ObservableObject
{
    [ObservableProperty]
    private string workoutTitle = string.Empty;

    [ObservableProperty]
    private string workoutSummary = string.Empty;

    [RelayCommand]
    private void Load()
    {
        if (launcher.Pending is not { } plan)
        {
            return;
        }

        var card = texts.CreateCard(plan);
        WorkoutTitle = card.Title;
        WorkoutSummary = card.Subtitle;
    }
}
