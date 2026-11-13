using Ccw.Boxing.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.ActiveWorkout.Views;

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
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }
}
