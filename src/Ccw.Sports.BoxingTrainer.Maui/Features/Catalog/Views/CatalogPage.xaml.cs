using Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.ViewModels;
using CommunityToolkit.Maui.Extensions;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.Views;

/// <summary>The template catalog tab: workout templates grouped by training objective, one tap to start.</summary>
public partial class CatalogPage : ContentPage
{
    private readonly CatalogViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public CatalogPage(CatalogViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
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
