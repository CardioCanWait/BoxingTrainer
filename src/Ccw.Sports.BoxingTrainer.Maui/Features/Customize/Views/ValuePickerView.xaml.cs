using CommunityToolkit.Maui.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Customize.Views;

/// <summary>
/// The timer-style picker of the customize screen: a CommunityToolkit popup anchored to the bottom of the screen with one or two snapping wheels (numbers, or minutes and seconds) above Cancel and OK, so the
/// customize screen stays visible (dimmed) above it. Tapping outside or the system back button dismisses it like Cancel; whichever way it closes, the pending result is completed, and merely backgrounding
/// the app does not close it.
/// </summary>
public partial class ValuePickerView : Popup
{
    /// <summary>Creates the picker for its view model and tells the closer how to close it.</summary>
    public ValuePickerView(ValuePickerViewModel viewModel, PopupCloser closer)
    {
        InitializeComponent();
        BindingContext = viewModel;
        closer.Attach(() => CloseAsync());
        SheetPopupHost.ShowScreenBehind(this);
        Closed += (_, _) => viewModel.AbandonCommand.Execute(null);
    }
}
