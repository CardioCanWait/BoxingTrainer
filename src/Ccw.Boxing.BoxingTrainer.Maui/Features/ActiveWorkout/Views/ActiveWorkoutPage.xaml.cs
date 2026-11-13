using Ccw.Boxing.BoxingTrainer.Maui.Features.ActiveWorkout.ViewModels;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.ActiveWorkout.Views;

/// <summary>Interim destination of every workout start: names the started workout. Replaced by the guided workout screen in a later story.</summary>
public partial class ActiveWorkoutPage : ContentPage
{
    private readonly ActiveWorkoutViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public ActiveWorkoutPage(ActiveWorkoutViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadCommand.Execute(null);
    }
}
