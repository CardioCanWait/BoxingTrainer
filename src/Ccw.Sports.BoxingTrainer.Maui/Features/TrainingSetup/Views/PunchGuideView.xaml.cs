using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using CommunityToolkit.Maui.Views;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.Views;

/// <summary>The punch guide pop-up: a bottom sheet with the six numbered punches, scrolling within part of the screen height.</summary>
public partial class PunchGuideView : Popup
{
    private const double CardsHeightShare = 0.62;

    /// <summary>Creates the pop-up for its view model, tells the closer how to close it and limits the cards to the given screen height.</summary>
    public PunchGuideView(PunchGuideViewModel viewModel, PopupCloser closer, double screenHeight)
    {
        InitializeComponent();
        BindingContext = viewModel;
        closer.Attach(() => CloseAsync());
        SheetPopupHost.ShowScreenBehind(this);
        // A pop-up has no page lifecycle: its visit lasts from opening to closing, and its cards are static, so they are ready at once.
        Opened += (_, _) =>
        {
            GuideScrollDepthBehavior.BeginVisit();
            GuideScrollDepthBehavior.IsContentReady = true;
        };
        Closed += (_, _) => GuideScrollDepthBehavior.EndVisit();
        // A page that was not measured yet reports no height; the cards are then left to size themselves.
        if (screenHeight > 0)
        {
            CardsScroll.MaximumHeightRequest = screenHeight * CardsHeightShare;
        }
    }
}
