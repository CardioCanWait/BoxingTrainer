using Ccw.Sports.BoxingTrainer.Maui.Features.AppUpdate.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.AppUpdate.Views;

/// <summary>
/// The "new version" pop-up, shown as a modal page by <c>UpdatePopupCoordinator</c>: the new-version notice, the notes of every version released since the installed one (headings, paragraphs, bullets and images,
/// newest first), and either the optional Not now and Update buttons or the required-update message with a single Update button. It only displays <see cref="UpdateAvailableViewModel"/>.
/// </summary>
public partial class UpdateAvailablePage : ContentPage
{
    public UpdateAvailablePage(UpdateAvailableViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <summary>Prevents the system back action from dismissing a mandatory update prompt.</summary>
    protected override bool OnBackButtonPressed() =>
        BindingContext is UpdateAvailableViewModel { IsRequired: true } || base.OnBackButtonPressed();
}
