using System.ComponentModel;
using Ccw.Sports.BoxingTrainer.Maui.Features.Summary.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Summary.Views;

/// <summary>The read-only workout summary page: the goal with its explanation, then each block with its combinations and breaks, reachable from the Start Workout pop-up. Its scroll depth is reported once the summary is shown.</summary>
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
        SummaryScrollDepthBehavior.BeginVisit();
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.LoadCommand.Execute(null);
        SummaryScrollDepthBehavior.IsContentReady = _viewModel.HasSummary;
    }

    protected override void OnDisappearing()
    {
        SummaryScrollDepthBehavior.EndVisit();
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        base.OnDisappearing();
    }

    // Scroll depth is measured once the whole summary is assigned, not while the cards are still empty.
    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(WorkoutSummaryViewModel.HasSummary))
            SummaryScrollDepthBehavior.IsContentReady = _viewModel.HasSummary;
    }
}
