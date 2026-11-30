using Ccw.Sports.BoxingTrainer.Maui.Features.About.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.ActiveWorkout.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Customize.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Summary.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Home.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Navigation.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.Features.Notifications.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Survey.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.Views;
using Ccw.Sports.BoxingTrainer.Maui.Features.Widgets.Views;

namespace Ccw.Sports.BoxingTrainer.Maui;

/// <summary>
/// The app's navigation frame: hosts the main pages and provides a flyout drawer menu with
/// About &amp; Privacy and in-app Language selection whose actions are bound to <see cref="AppMenuViewModel"/>.
/// </summary>
public partial class AppShell : Shell
{
    /// <summary>Registered Shell route for the app's primary page.</summary>
    public const string HomeRoute = nameof(HomePage);

    /// <summary>Registered Shell route for app notification settings.</summary>
    public const string NotificationsRoute = nameof(NotificationsPage);

    /// <summary>Registered Shell route for the widgets page.</summary>
    public const string WidgetsRoute = nameof(WidgetSettingsPage);

    /// <summary>Registered Shell route of the optional workout customization screen.</summary>
    public const string CustomizeRoute = nameof(CustomizePage);

    /// <summary>Registered Shell route of the training settings page.</summary>
    public const string TrainingSettingsRoute = nameof(TrainingSettingsPage);

    /// <summary>Registered Shell route of the read-only workout summary page.</summary>
    public const string SummaryRoute = nameof(WorkoutSummaryPage);

    /// <summary>Registered Shell route of the About &amp; Privacy page.</summary>
    public const string AboutRoute = nameof(AboutPrivacyPage);

    /// <summary>Registered Shell route of the workout destination every workout start navigates to.</summary>
    public const string ActiveWorkoutRoute = nameof(ActiveWorkoutPage);

    /// <summary>Registered Shell route of the post-workout survey.</summary>
    public const string SurveyRoute = nameof(WorkoutSurveyPage);

    public AppShell(AppMenuViewModel menu)
    {
        InitializeComponent();
        BindingContext = menu;
        Navigated += (_, _) => TrackCurrentPageTitle();
        Routing.RegisterRoute(AboutRoute, typeof(AboutPrivacyPage));
        Routing.RegisterRoute(NotificationsRoute, typeof(NotificationsPage));
        Routing.RegisterRoute(WidgetsRoute, typeof(WidgetSettingsPage));
        Routing.RegisterRoute(TrainingSettingsRoute, typeof(TrainingSettingsPage));
        Routing.RegisterRoute(CustomizeRoute, typeof(CustomizePage));
        Routing.RegisterRoute(SummaryRoute, typeof(WorkoutSummaryPage));
        Routing.RegisterRoute(ActiveWorkoutRoute, typeof(ActiveWorkoutPage));
        Routing.RegisterRoute(SurveyRoute, typeof(WorkoutSurveyPage));
    }

    private Page? _titledPage;

    /// <summary>
    /// Mirrors the current page's Title into the title bar's display-face label, and keeps it in sync when that page's Title changes
    /// (for example after an in-app language switch).
    /// </summary>
    private void TrackCurrentPageTitle()
    {
        if (_titledPage is not null)
            _titledPage.PropertyChanged -= OnTitledPagePropertyChanged;

        _titledPage = CurrentPage;
        if (_titledPage is not null)
            _titledPage.PropertyChanged += OnTitledPagePropertyChanged;

        ApplyTitleBarState();
    }

    private void OnTitledPagePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == Page.TitleProperty.PropertyName)
            TitleLabel.Text = _titledPage?.Title;
    }

    private void ApplyTitleBarState()
    {
        TitleLabel.Text = _titledPage?.Title;
        var isHome = _titledPage is HomePage;
        TitleBrandIcon.IsVisible = isHome;
        var styleKey = isHome ? "CardTitle" : "NavBarTitle";
        if (Microsoft.Maui.Controls.Application.Current?.Resources.TryGetValue(styleKey, out var styleObj) == true
            && styleObj is Style titleStyle)
        {
            TitleLabel.Style = titleStyle;
        }
    }

    /// <summary>
    /// Refreshes the language row's flag each time the drawer opens. The language is chosen in a modal picker
    /// opened from the (then closed) drawer and the picker has no change event, so opening the drawer is the first
    /// moment the new flag becomes visible.
    /// </summary>
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == FlyoutIsPresentedProperty.PropertyName && FlyoutIsPresented)
            (BindingContext as AppMenuViewModel)?.RefreshLanguageFlagCommand.Execute(null);
    }

    /// <summary>Closes an open drawer first, as users expect from the system Back action, before leaving the app.</summary>
    protected override bool OnBackButtonPressed()
    {
        if (!FlyoutIsPresented)
            return base.OnBackButtonPressed();

        FlyoutIsPresented = false;
        return true;
    }
}
