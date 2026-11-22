using Ccw.Sports.BoxingTrainer.Maui.Features.Home.ViewModels;
using CommunityToolkit.Maui.Extensions;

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

    /// <summary>Reloads when the screen is navigated to (for example when switching back to the tab), but not when the Start Workout popup closes, so the cards do not flicker behind it.</summary>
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
