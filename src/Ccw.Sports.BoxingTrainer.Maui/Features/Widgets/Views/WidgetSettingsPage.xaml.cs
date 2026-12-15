using System.ComponentModel;
using Ccw.Sports.BoxingTrainer.Maui.Features.Widgets.ViewModels;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Widgets.Views;

/// <summary>
/// The widgets page: a gallery of widget previews with Add buttons, and the controls that style every widget. The code-behind only connects the palette
/// view to the view model: a touch or drag on the palette becomes a colour through <see cref="WidgetSettingsViewModel.SelectPalettePositionCommand"/>, and a colour
/// change moves the palette's ring and redraws the transparency chequerboard once with its colours.
/// </summary>
public partial class WidgetSettingsPage : ContentPage
{
    private readonly WidgetSettingsViewModel _viewModel;
    private readonly PaletteDrawable _palette = new();

    public WidgetSettingsPage(WidgetSettingsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;

        _palette.SelectedColorHex = _viewModel.BackgroundColorHex;
        PaletteView.Drawable = _palette;
        PreviewTransparencyGrid.Drawable = new TransparencyGridDrawable
        {
            CellSize = 10f,
            LightColor = Color.FromArgb("#F2F2F2"),
            DarkColor = Color.FromArgb("#D6D6D6"),
        };
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        WidgetScrollDepthBehavior.BeginVisit();
        WidgetScrollDepthBehavior.IsContentReady = true;
    }

    protected override void OnDisappearing()
    {
        WidgetScrollDepthBehavior.EndVisit();
        base.OnDisappearing();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(WidgetSettingsViewModel.BackgroundColorHex))
            return;

        _palette.SelectedColorHex = _viewModel.BackgroundColorHex;
        PaletteView.Invalidate();
    }

    private void OnPaletteTouched(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0 || PaletteView.Width <= 0 || PaletteView.Height <= 0)
            return;

        var touch = e.Touches[0];
        _viewModel.SelectPalettePositionCommand.Execute(new Point(touch.X / PaletteView.Width, touch.Y / PaletteView.Height));
    }
}
