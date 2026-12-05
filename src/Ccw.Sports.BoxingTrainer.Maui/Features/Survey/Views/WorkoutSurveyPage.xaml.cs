using Ccw.Sports.BoxingTrainer.Maui.Features.Survey.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Survey.Views;

/// <summary>The short feedback page shown after a workout: two questions answered on three-position sliders, one button that saves them and a line saying what that does to the next workout. The system Back gesture saves the answers too.</summary>
public partial class WorkoutSurveyPage : ContentPage
{
    private readonly WorkoutSurveyViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public WorkoutSurveyPage(WorkoutSurveyViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <summary>Saves the answers instead of dropping them when the system Back gesture or button is used; the view model navigates back itself once they are stored. Back is swallowed while a save is already running, so repeated presses cannot start several saves or navigations.</summary>
    protected override bool OnBackButtonPressed()
    {
        if (_viewModel.SubmitCommand.CanExecute(null))
        {
            _ = _viewModel.SubmitCommand.ExecuteAsync(null);
        }

        return true;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }
}
