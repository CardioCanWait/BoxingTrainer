using Ccw.Sports.BoxingTrainer.Maui.Features.Catalog.ViewModels;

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

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadCommand.Execute(null);
    }
}
