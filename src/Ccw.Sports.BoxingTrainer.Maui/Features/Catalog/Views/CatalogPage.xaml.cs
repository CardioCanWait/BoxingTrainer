using Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using CommunityToolkit.Maui.Extensions;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.Views;

/// <summary>The Workouts destination: authored workouts and focus-based generation in the selected sport.</summary>
public partial class CatalogPage : ContentPage
{
    private readonly CatalogViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public CatalogPage(CatalogViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Only the button that became checked reports the pick; the one that lost the check is ignored.
    private void OnSportCheckedChanged(object? sender, CheckedChangedEventArgs args)
    {
        if (args.Value && sender is RadioButton { BindingContext: SportOption option })
        {
            _viewModel.SelectSportCommand.Execute(option);
        }
    }

    /// <summary>Reloads when the tab is navigated to, but not when the Start Workout popup closes.</summary>
    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (args.WasPreviousPageACommunityToolkitPopupPage())
        {
            return;
        }

        _viewModel.LoadCommand.Execute(null);
    }
}
