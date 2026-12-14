using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.Views;

/// <summary>The coach choices used by the setup tour and training settings; the settings page can opt into showing the command pause control while onboarding keeps its focused voice choices.</summary>
public partial class CoachSetupView : ContentView
{
    /// <summary>Controls whether this view includes the command pause control.</summary>
    public static readonly BindableProperty ShowCommandSpacingProperty = BindableProperty.Create(nameof(ShowCommandSpacing), typeof(bool), typeof(CoachSetupView), false);

    /// <summary>Creates the view.</summary>
    public CoachSetupView() => InitializeComponent();

    /// <summary>Whether to show the command pause setting under the voice options.</summary>
    public bool ShowCommandSpacing
    {
        get => (bool)GetValue(ShowCommandSpacingProperty);
        set => SetValue(ShowCommandSpacingProperty, value);
    }

    // Only the button that became checked reports the pick; the one that lost the check is ignored.
    private void OnVoiceCheckedChanged(object? sender, CheckedChangedEventArgs args)
    {
        if (args.Value && sender is RadioButton { BindingContext: VoiceOption option } && BindingContext is CoachSetupViewModel viewModel)
        {
            viewModel.SelectVoiceCommand.Execute(option);
        }
    }
}
