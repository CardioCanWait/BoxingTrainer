using Ccw.Sports.BoxingTrainer.Maui.Features.About.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.About.Views;

/// <summary>
/// The About &amp; Privacy page: an About tab and a Privacy tab switched by two buttons. Every tap on the page is counted by
/// <see cref="AboutPrivacyViewModel"/>, which reveals the developer console after enough taps; each time the page appears the
/// view model is reset so that reveal never survives a visit.
/// </summary>
public partial class AboutPrivacyPage : ContentPage
{
    private readonly AboutPrivacyViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public AboutPrivacyPage(AboutPrivacyViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.ResetCommand.Execute(null);
    }
}
