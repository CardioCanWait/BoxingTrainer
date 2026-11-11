namespace Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driving;

/// <summary>
/// The app's way of telling the platform widget host that widget content or appearance changed. The widgets page calls it after saving
/// settings so placed widgets redraw (Android AppWidgetManager, iOS WidgetKit timeline reload), and a platform adapter implements it.
/// Heads without widgets register a no-op implementation, so callers never need to know whether the platform has widgets.
/// </summary>
public interface IWidgetUpdaterPort
{
    /// <summary>Redraws or reloads every placed widget of the app so it shows the current data and appearance.</summary>
    Task RefreshWidgetsAsync();

    /// <summary>(Re)arms the periodic self-refresh of the placed widgets using the saved refresh interval.</summary>
    Task ScheduleAutoRefreshAsync();
}
