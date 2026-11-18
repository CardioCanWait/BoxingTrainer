using Ccw.Sports.BoxingTrainer.Maui.Features.Summary.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Summary.Views;

/// <summary>The read-only workout summary page: the goal with its explanation, then each block with its combinations and breaks, reachable from the Start Workout pop-up.</summary>
public partial class WorkoutSummaryPage : ContentPage
{
    private readonly WorkoutSummaryViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public WorkoutSummaryPage(WorkoutSummaryViewModel viewModel)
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
