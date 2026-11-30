using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.Views;

/// <summary>The coach choices used by the setup tour and the training settings page; its binding context is a <see cref="CoachSetupViewModel"/>.</summary>
public partial class CoachSetupView : ContentView
{
    /// <summary>Creates the view.</summary>
    public CoachSetupView() => InitializeComponent();

    // Only the button that became checked reports the pick; the one that lost the check is ignored.
    private void OnVoiceCheckedChanged(object? sender, CheckedChangedEventArgs args)
    {
        if (args.Value && sender is RadioButton { BindingContext: VoiceOption option } && BindingContext is CoachSetupViewModel viewModel)
        {
            viewModel.SelectVoiceCommand.Execute(option);
        }
    }
}
