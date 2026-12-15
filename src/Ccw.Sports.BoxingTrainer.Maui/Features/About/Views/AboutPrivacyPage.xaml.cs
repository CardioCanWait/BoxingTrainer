using Ccw.Sports.BoxingTrainer.Maui.Features.About.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.About.Views;

/// <summary>
/// The About &amp; Privacy page: an About tab and a Privacy tab switched by two buttons. Every tap on the page is counted by
/// <see cref="AboutPrivacyViewModel"/>, which reveals the developer console after enough taps; each time the page appears the
/// view model is reset so that reveal never survives a visit. Shell passes navigation queries to the view model (its
/// binding context), which picks the tab the visit opens on.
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

    // The tap recognizer lives on the scrolled content, so the content is stretched to at least the visible height to let taps on empty space count too.
    private void OnPageScrollSizeChanged(object? sender, EventArgs e) => PageContent.MinimumHeightRequest = PageScroll.Height;

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        AboutScrollDepthBehavior.BeginVisit();
        _viewModel.ResetCommand.Execute(null);
        await _viewModel.LoadCommand.ExecuteAsync(null);
        // The release notes are part of the reading surface, so measuring starts once they are loaded.
        AboutScrollDepthBehavior.IsContentReady = true;
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        AboutScrollDepthBehavior.EndVisit();
        base.OnDisappearing();
    }
}
