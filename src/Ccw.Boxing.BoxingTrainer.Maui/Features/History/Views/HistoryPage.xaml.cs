using Ccw.Boxing.BoxingTrainer.Maui.Features.History.ViewModels;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.History.Views;

/// <summary>The history tab: the workouts the user did, newest first.</summary>
public partial class HistoryPage : ContentPage
{
    private readonly HistoryViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public HistoryPage(HistoryViewModel viewModel)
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
