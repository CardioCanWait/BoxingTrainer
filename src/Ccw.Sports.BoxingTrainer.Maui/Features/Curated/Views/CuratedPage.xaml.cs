using Ccw.Sports.BoxingTrainer.Maui.Features.Curated.ViewModels;
using CommunityToolkit.Maui.Extensions;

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
