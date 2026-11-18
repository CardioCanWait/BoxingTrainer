using Ccw.Sports.BoxingTrainer.Maui.Features.VoiceCues.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.VoiceCues.Views;

/// <summary>The voice cues page, reachable from the navigation drawer: names or numbers, plus the opposite-side hint.</summary>
public partial class VoiceCuesPage : ContentPage
{
    /// <summary>Creates the page with its view model.</summary>
    public VoiceCuesPage(VoiceCuesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
