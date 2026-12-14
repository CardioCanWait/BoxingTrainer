using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.Views;

/// <summary>The coach choices used by the setup tour and training settings; the settings page can opt into showing the command pause control while onboarding keeps its focused voice choices.</summary>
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
