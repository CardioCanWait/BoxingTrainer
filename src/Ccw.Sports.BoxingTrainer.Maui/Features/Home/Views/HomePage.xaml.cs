using Ccw.Sports.BoxingTrainer.Maui.Features.Home.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Home.Views;

/// <summary>
/// The app's home screen: the prominent "Recommended for You" card that starts a workout with one tap. It loads the recommendation each time it appears,
/// because finishing a workout changes what is recommended next.
/// </summary>
public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _viewModel;

    /// <summary>Creates the home page with its view model.</summary>
    public HomePage(HomeViewModel viewModel)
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
