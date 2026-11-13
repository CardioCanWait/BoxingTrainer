using Ccw.Boxing.BoxingTrainer.Maui.Features.Home.ViewModels;
using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Navigation;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Home.Views;

/// <summary>
/// The app's home screen: the prominent "Recommended for You" card that starts a workout with one tap. It loads the recommendation each time it appears,
/// because finishing a workout changes what is recommended next, and keeps the development-only console shortcut.
/// </summary>
public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _viewModel;
    private readonly AppNavigationService _navigation;

    /// <summary>Creates the home page with its view model.</summary>
    public HomePage(HomeViewModel viewModel, AppNavigationService navigation)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        _navigation = navigation;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    private async void OnOpenDevConsoleClicked(object? sender, EventArgs e) => await _navigation.NavigateToDevConsoleAsync();
}
