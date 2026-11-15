using Ccw.Sports.BoxingTrainer.Maui.Features.Favorites.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Favorites.Views;

/// <summary>The favorites tab: the user's saved workouts with one tap to start and a remove button.</summary>
public partial class FavoritesPage : ContentPage
{
    private readonly FavoritesViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public FavoritesPage(FavoritesViewModel viewModel)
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
