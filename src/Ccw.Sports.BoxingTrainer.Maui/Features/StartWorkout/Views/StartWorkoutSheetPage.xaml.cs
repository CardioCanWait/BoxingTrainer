using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.Views;

/// <summary>
/// The shared "Start Workout" bottom sheet shown when a workout is tapped: a modal page, in the app's normal page background, that shows the workout's title and summary line above
/// Start, Customize and See Summary at the bottom. Tapping the empty area above the sheet or the system back button closes it without doing anything. Android modal pages do not
/// show the screen underneath, so the sheet is not a see-through overlay.
/// </summary>
public partial class StartWorkoutSheetPage : ContentPage
{
    /// <summary>Creates the sheet for a workout and tells the closer how to close it.</summary>
    public StartWorkoutSheetPage(StartWorkoutSheetViewModel viewModel, PopupCloser closer)
    {
        InitializeComponent();
        BindingContext = viewModel;
        closer.Attach(() => Navigation.PopModalAsync(false));
    }
}
