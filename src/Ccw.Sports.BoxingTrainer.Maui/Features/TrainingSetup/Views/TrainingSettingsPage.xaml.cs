using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using CommunityToolkit.Maui.Extensions;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.Views;

/// <summary>The training settings page, reachable from the navigation drawer: sports, the way the coach calls moves and the coach voice.</summary>
public partial class TrainingSettingsPage : ContentPage
{
    private readonly TrainingSettingsViewModel _viewModel;

    /// <summary>Creates the page with its view model.</summary>
    public TrainingSettingsPage(TrainingSettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <summary>Loads the saved choices when the page is navigated to, but not when the punch guide pop-up closes.</summary>
    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (args.WasPreviousPageACommunityToolkitPopupPage())
        {
            return;
        }

        _viewModel.LoadCommand.Execute(null);
    }

    private void OnCombinationCueChecked(object? sender, CheckedChangedEventArgs args)
    {
        if (args.Value && sender is RadioButton { BindingContext: CombinationCueOption option })
        {
            _viewModel.CombinationCue?.SelectCommand.Execute(option);
        }
    }

    private async void OnCombinationCuePreview(object? sender, EventArgs args)
    {
        if (sender is Button { BindingContext: CombinationCueOption option } && _viewModel.CombinationCue is { } cues)
        {
            await cues.PreviewCommand.ExecuteAsync(option);
        }
    }

    /// <summary>Finishes a pending tempo write before leaving, so the next page load sees the selected value.</summary>
    protected override async void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);
        await _viewModel.Coach.SaveTempoCommand.ExecuteAsync(null);
    }
}
