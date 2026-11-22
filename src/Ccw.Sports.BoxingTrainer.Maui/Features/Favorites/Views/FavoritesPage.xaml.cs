using Ccw.Sports.BoxingTrainer.Maui.Features.Favorites.ViewModels;
using CommunityToolkit.Maui.Extensions;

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

    /// <summary>Reloads when the tab is navigated to, but not when the Start Workout popup closes.</summary>
    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (args.WasPreviousPageACommunityToolkitPopupPage())
        {
            return;
        }

        await _viewModel.LoadCommand.ExecuteAsync(null);
    }
}
