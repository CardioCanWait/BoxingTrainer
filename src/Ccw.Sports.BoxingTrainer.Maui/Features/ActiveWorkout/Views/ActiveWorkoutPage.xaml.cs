using Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.Views;

/// <summary>Destination of every workout start: runs the handed-over workout on the execution engine and shows its progress.</summary>
public partial class ActiveWorkoutPage : ContentPage
{
    private readonly ActiveWorkoutViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public ActiveWorkoutPage(ActiveWorkoutViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // The workout is read from a distance with no touching, so the screen must not time out while it is open.
        DeviceDisplay.Current.KeepScreenOn = true;
        await _viewModel.LoadCommand.ExecuteAsync(null);
        _viewModel.ResumeAfterSettingsCommand.Execute(null);
    }

    protected override void OnDisappearing()
    {
        DeviceDisplay.Current.KeepScreenOn = false;
        base.OnDisappearing();
    }

    /// <summary>The system Back action asks for confirmation (through the view model) instead of leaving a running workout.</summary>
    protected override bool OnBackButtonPressed()
    {
        _viewModel.EndCommand.Execute(null);
        return true;
    }
}
