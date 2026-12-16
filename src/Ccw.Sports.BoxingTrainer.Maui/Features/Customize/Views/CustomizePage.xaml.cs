using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.ViewModels;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;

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
    /// The scroll-depth visit follows the same rule: it starts with the defaults load and its content is ready once they are loaded, while returning from a popup continues the same visit.
    /// </summary>
    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (args.WasPreviousPageACommunityToolkitPopupPage())
        {
            return;
        }

        CustomizeScrollDepthBehavior.BeginVisit();
        await _viewModel.LoadCommand.ExecuteAsync(null);
        CustomizeScrollDepthBehavior.IsContentReady = true;
    }

    /// <summary>
    /// Ends the scroll-depth visit when the user really leaves the screen. Opening the value picker also navigates away from it, to the toolkit's popup page, which belongs to the toolkit's assembly,
    /// so every other destination (including none, as on modal or root teardown) ends the visit and the 100% milestone cannot be reported twice.
    /// </summary>
    protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);
        if (args.DestinationPage?.GetType().Assembly != typeof(Popup).Assembly)
        {
            CustomizeScrollDepthBehavior.EndVisit();
        }
    }
}
