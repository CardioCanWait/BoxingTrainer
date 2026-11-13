using Ccw.Boxing.BoxingTrainer.Maui.Features.Customize.ViewModels;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Customize.Views;

/// <summary>The optional customization screen: a single page of controls with a start button, reachable from the home screen.</summary>
public partial class CustomizePage : ContentPage
{
    private readonly CustomizeViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public CustomizePage(CustomizeViewModel viewModel)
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
