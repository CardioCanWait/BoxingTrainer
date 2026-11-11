using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Navigation;

namespace Ccw.Boxing.BoxingTrainer.Maui;

/// <summary>
/// Exists as the app's entry-point UI, providing a minimal surface
/// to launch the developer console during development.
/// </summary>
public partial class MainPage : ContentPage
{
    private readonly AppNavigationService _navigation;

    public MainPage(AppNavigationService navigation)
    {
        InitializeComponent();
        _navigation = navigation;
    }

    private async void OnOpenDevConsoleClicked(object sender, EventArgs e)
        => await _navigation.NavigateToDevConsoleAsync();
}
