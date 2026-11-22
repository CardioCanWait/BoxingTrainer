using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Customize.Views;

/// <summary>
/// The timer-style picker sheet of the customize screen: a modal page with one or two snapping wheels (numbers, or minutes and seconds) above Cancel and OK. Tapping the empty area above the sheet
/// or the system back button cancels.
/// </summary>
public partial class ValuePickerPage : ContentPage
{
    private readonly ValuePickerViewModel _viewModel;

    /// <summary>Creates the sheet for its view model and tells the closer how to close it.</summary>
    public ValuePickerPage(ValuePickerViewModel viewModel, PopupCloser closer)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        closer.Attach(() => Navigation.PopModalAsync(false));
    }

    /// <summary>The system back button cancels the picker (and closes the sheet) like the Cancel button; backgrounding the app does not, so the sheet is still there when the user returns.</summary>
    protected override bool OnBackButtonPressed()
    {
        _viewModel.CancelCommand.Execute(null);
        return true;
    }
}
