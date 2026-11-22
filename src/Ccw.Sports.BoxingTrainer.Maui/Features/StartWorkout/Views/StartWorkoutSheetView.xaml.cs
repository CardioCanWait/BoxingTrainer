using CommunityToolkit.Maui.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.Views;

/// <summary>
/// The shared "Start Workout" bottom sheet shown when a workout is tapped: a CommunityToolkit popup anchored to the bottom of the screen that opened it, so that screen stays visible (dimmed) above it. It shows the
/// workout's title and summary line above Start, Customize and See Summary. Tapping outside the sheet or the system back button dismisses it without doing anything.
/// </summary>
public partial class StartWorkoutSheetView : Popup
{
    /// <summary>Creates the sheet for a workout and tells the closer how to close it.</summary>
    public StartWorkoutSheetView(StartWorkoutSheetViewModel viewModel, PopupCloser closer)
    {
        InitializeComponent();
        BindingContext = viewModel;
        closer.Attach(() => CloseAsync());
        SheetPopupHost.ShowScreenBehind(this);
    }
}
