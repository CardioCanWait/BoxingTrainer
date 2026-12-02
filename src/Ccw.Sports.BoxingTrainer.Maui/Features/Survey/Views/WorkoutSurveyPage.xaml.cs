using Ccw.Sports.BoxingTrainer.Maui.Features.Survey.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Survey.Views;

/// <summary>The short feedback page shown after a workout: three questions answered on three-position sliders and one button that saves them. The system Back gesture saves the answers too.</summary>
public partial class WorkoutSurveyPage : ContentPage
{
    private readonly WorkoutSurveyViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public WorkoutSurveyPage(WorkoutSurveyViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <summary>Saves the answers instead of dropping them when the system Back gesture or button is used; the view model navigates back itself once they are stored.</summary>
    protected override bool OnBackButtonPressed()
    {
        _ = _viewModel.SubmitCommand.ExecuteAsync(null);
        return true;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }
}
