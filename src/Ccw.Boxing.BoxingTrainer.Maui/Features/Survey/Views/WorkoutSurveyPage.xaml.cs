using Ccw.Boxing.BoxingTrainer.Maui.Features.Survey.ViewModels;

namespace Ccw.Boxing.BoxingTrainer.Maui.Features.Survey.Views;

/// <summary>The short feedback page shown after a workout: three questions answered with large buttons.</summary>
public partial class WorkoutSurveyPage : ContentPage
{
    private readonly WorkoutSurveyViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public WorkoutSurveyPage(WorkoutSurveyViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }
}
