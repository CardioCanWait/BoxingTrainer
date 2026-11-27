using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.Views;

/// <summary>
/// The first-start setup tour, shown as the window's only page before the app's screens (see <see cref="App"/>). The system Back action goes to the previous
/// page of the tour and does nothing on the first one, so the tour is left only by finishing or skipping it.
/// </summary>
public partial class OnboardingPage : ContentPage
{
    private readonly OnboardingViewModel _viewModel;

    /// <summary>Creates the page with its view model and loads the saved choices.</summary>
    public OnboardingPage(OnboardingViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(OnboardingViewModel.PageIndex))
            {
                _ = PageScroll.ScrollToAsync(0, 0, false);
            }
        };
        viewModel.LoadCommand.Execute(null);
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        _viewModel.BackCommand.Execute(null);
        return true;
    }
}
