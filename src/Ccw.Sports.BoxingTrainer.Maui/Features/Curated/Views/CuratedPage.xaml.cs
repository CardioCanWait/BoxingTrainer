using Ccw.Sports.BoxingTrainer.Maui.Features.Curated.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Curated.Views;

/// <summary>The curated workouts tab: the cached curated workouts with a favorite star and one tap to start.</summary>
public partial class CuratedPage : ContentPage
{
    private readonly CuratedViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public CuratedPage(CuratedViewModel viewModel)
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
