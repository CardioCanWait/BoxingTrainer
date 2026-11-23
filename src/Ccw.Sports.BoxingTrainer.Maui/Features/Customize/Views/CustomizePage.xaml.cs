using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.ViewModels;
using CommunityToolkit.Maui.Extensions;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Customize.Views;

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

    /// <summary>
    /// Loads the defaults when the screen is navigated to, but not when a popup that opened from it (the value picker) closes and the screen shows again: that would throw away what the user just chose.
    /// </summary>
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
