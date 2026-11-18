using Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Services;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Widgets;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ccw.Sports.BoxingTrainer.Maui.Features.Widgets.ViewModels;

/// <summary>
/// Owns the widgets page: the gallery of widget previews with an Add button, and the controls that style every widget (background colour from a palette, opacity on
/// Android, system or custom look on Apple, refresh interval on Android) with a live preview. It loads and saves through <see cref="WidgetAppearanceService"/>,
/// adds widgets through <see cref="WidgetPinService"/> (every card has an Add button; where the platform cannot pin, it opens written instructions instead). Navigation and dialogs go through
/// <see cref="IAppNavigationService"/>; the platform comes from <see cref="WidgetPlatformInfo"/>. Colours are kept as <c>#RRGGBB</c> text and converted only for display.
/// </summary>
public partial class WidgetSettingsViewModel : ObservableObject
{
    private readonly WidgetAppearanceService _appearance;
    private readonly WidgetPinService _pin;
    private readonly WidgetPlatformInfo _platform;
    private readonly IAppNavigationService _navigation;

    /// <summary>The background colour as <c>#RRGGBB</c>; set it from the palette with <see cref="SelectPalettePositionCommand"/>.</summary>
    [ObservableProperty]
    private string backgroundColorHex = "#1E1E1E";

    /// <summary>The background opacity from 0 to 1; Android only.</summary>
    [ObservableProperty]
    private double opacity = 1;

    /// <summary>The auto-refresh interval in minutes, at least 5; Android only.</summary>
    [ObservableProperty]
    private double refreshIntervalMinutes = 60;

    /// <summary>
    /// How see-through the background is, 0 (opaque) to 1 (fully transparent): the opposite of <see cref="Opacity"/>, which is what is stored and drawn. The page's
    /// slider and label use it, because the label says "Transparency" and must grow as the widget becomes more see-through.
    /// </summary>
    public double Transparency
    {
        get => 1 - Opacity;
        set => Opacity = 1 - Math.Clamp(value, 0, 1);
    }

    /// <summary>The Apple look: 0 is the system appearance, 1 is the custom colour.</summary>
    [ObservableProperty]
    private int appleAppearanceIndex = 1;

    [ObservableProperty]
    private Color previewColor = Colors.Transparent;

    [ObservableProperty]
    private Color previewTextColor = Colors.White;

    [ObservableProperty]
    private string previewDescription = string.Empty;

    public WidgetSettingsViewModel(WidgetAppearanceService appearance, WidgetPinService pin, WidgetPlatformInfo platform, IAppNavigationService navigation)
    {
        _appearance = appearance;
        _pin = pin;
        _platform = platform;
        _navigation = navigation;

        var saved = appearance.Handle(new GetWidgetAppearanceQuery());
        BackgroundColorHex = saved.BackgroundColorHex;
        Opacity = saved.BackgroundOpacity;
        RefreshIntervalMinutes = saved.RefreshIntervalMinutes;
        AppleAppearanceIndex = saved.AppleAppearance == "system" ? 0 : 1;
        UpdatePreview();
    }

    /// <summary>The widgets the app offers, shown as cards so users see what each looks like before adding one.</summary>
    public IReadOnlyList<WidgetPreviewCard> WidgetPreviews => WidgetPreviewCard.All;

    /// <summary>Whether to tell the user that widgets can be resized after adding: Android launchers resize any widget, an Apple widget's size is chosen when it is added.</summary>
    public bool ShowResizeHint => !_platform.IsApple;

    public bool IsApple => _platform.IsApple;

    /// <summary>Whether the opacity slider and the transparency grid apply; Apple draws the custom colour opaque.</summary>
    public bool IsAndroidAppearance => !_platform.IsApple;

    /// <summary>The auto-refresh interval applies to Android widgets; Apple decides its own refresh timing.</summary>
    public bool ShowRefreshInterval => !_platform.IsApple;

    /// <summary>Whether the colour palette and its preview apply: always on Android, only for the custom look on Apple.</summary>
    public bool ShowCustomControls => !_platform.IsApple || AppleAppearanceIndex == 1;

    /// <summary>Whether the explanation of the system look replaces the colour controls (Apple, system appearance).</summary>
    public bool ShowSystemPreview => _platform.IsApple && AppleAppearanceIndex == 0;

    /// <summary>The Apple look choices in the order of <see cref="AppleAppearanceIndex"/>.</summary>
    public IReadOnlyList<string> AppleAppearanceChoices { get; } = [AppResources.AppleWidgetSystemAppearance, AppResources.AppleWidgetCustomColor];

    /// <summary>The selected colour as a MAUI colour, for the palette marker.</summary>
    public Color PickerColor => SafeColor(BackgroundColorHex);

    /// <summary>Sets the colour from a position on the palette; the point holds fractions of the palette's width (X) and height (Y).</summary>
    [RelayCommand]
    private void SelectPalettePosition(Point position) => BackgroundColorHex = PurePaletteColor.FromPosition(position.X, position.Y);

    partial void OnBackgroundColorHexChanged(string value)
    {
        OnPropertyChanged(nameof(PickerColor));
        UpdatePreview();
    }

    partial void OnOpacityChanged(double value)
    {
        var clamped = Math.Clamp(value, 0, 1);
        if (clamped != value)
        {
            Opacity = clamped;
            return;
        }

        OnPropertyChanged(nameof(Transparency));
        UpdatePreview();
    }

    partial void OnRefreshIntervalMinutesChanged(double value)
    {
        var bounded = Math.Max(5, Math.Round(value, MidpointRounding.AwayFromZero));
        if (bounded != value)
            RefreshIntervalMinutes = bounded;
    }

    partial void OnAppleAppearanceIndexChanged(int value)
    {
        OnPropertyChanged(nameof(ShowCustomControls));
        OnPropertyChanged(nameof(ShowSystemPreview));
        UpdatePreview();
    }

    /// <summary>Saves the style, redraws the placed widgets, confirms to the user and returns to the previous page.</summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        await _appearance.Handle(new SaveWidgetAppearanceCommand(
            BackgroundColorHex, Opacity, RefreshIntervalMinutes, AppleAppearanceIndex == 0 ? "system" : "custom"));
        await _navigation.ShowMessageAsync(AppResources.WidgetSettingsTitle, AppResources.WidgetSettingsSavedMessage, AppResources.WidgetInstructionsDismiss);
        await _navigation.NavigateBackAsync();
    }

    /// <summary>Asks the system to pin the widget of a card to the home screen; when it cannot (iOS, a launcher without pin support, a declined request), the written instructions open instead, so the user is never left without a way forward.</summary>
    [RelayCommand]
    private async Task AddFromGalleryAsync(string? widgetKind)
    {
        if (string.IsNullOrEmpty(widgetKind))
            return;

        if (!await _pin.Handle(new RequestWidgetPinCommand(widgetKind)))
            await ShowInstructionsAsync();
    }

    /// <summary>Explains how to add a widget by hand on this platform.</summary>
    [RelayCommand]
    private Task ShowInstructionsAsync()
    {
        if (_platform.IsApple)
            return _navigation.ShowMessageAsync(AppResources.AddWidgetButton, AppResources.AppleWidgetInstructions, AppResources.WidgetInstructionsDismiss);
        if (_platform.IsAndroid)
            return _navigation.ShowMessageAsync(AppResources.AddWidgetButton, AppResources.AndroidWidgetInstructions, AppResources.WidgetInstructionsDismiss);

        return _navigation.ShowMessageAsync(AppResources.WidgetSettingsTitle, AppResources.WidgetsUnavailableMessage, AppResources.WidgetInstructionsDismiss);
    }

    private void UpdatePreview()
    {
        var baseColor = SafeColor(BackgroundColorHex);
        var alpha = _platform.IsApple ? 1f : (float)Math.Clamp(Opacity, 0, 1);
        PreviewColor = baseColor.WithAlpha(alpha);
        PreviewTextColor = SafeColor(PureWidgetAppearanceSettings.LegibleForeground(BackgroundColorHex, "#FFFFFF"));
        PreviewDescription = _platform.IsApple
            ? BackgroundColorHex
            : $"{BackgroundColorHex} | {string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResources.TransparencyFormat, 1f - alpha)}";
    }

    private static Color SafeColor(string hex)
    {
        try
        {
            return Color.FromArgb(hex);
        }
        catch (ArgumentException)
        {
            return Color.FromArgb("#1E1E1E");
        }
    }
}
