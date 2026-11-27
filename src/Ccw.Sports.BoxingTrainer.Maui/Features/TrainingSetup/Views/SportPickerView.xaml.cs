using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.Views;

/// <summary>The sport tiles used by the setup tour and the training settings page; its binding context is a <see cref="SportChoiceViewModel"/>.</summary>
public partial class SportPickerView : ContentView
{
    /// <summary>Creates the view.</summary>
    public SportPickerView() => InitializeComponent();

    /// <summary>Whether the "pick at least one" hint is shown; a screen whose own text already says so turns it off.</summary>
    public bool ShowsHint
    {
        get => PickHint.IsVisible;
        set => PickHint.IsVisible = value;
    }

    private void OnSportCheckedChanged(object? sender, CheckedChangedEventArgs args)
    {
        if (sender is CheckBox { BindingContext: SportOption option } && BindingContext is SportChoiceViewModel viewModel)
        {
            viewModel.ToggleCommand.Execute(option);
        }
    }
}
