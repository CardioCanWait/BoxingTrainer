using Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Queries;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driving;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Widgets;
using Ccw.Foundation.Abstractions;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Widgets.Services;

/// <summary>
/// The widgets page's use case for the user's widget style: loads the saved choices and saves new ones. Every value is bounded by
/// <see cref="PureWidgetAppearanceSettings.Create"/> before it is stored under the <see cref="WidgetSettingsKeys"/> the Android widget and the iOS settings
/// writer read, and only after that are the placed widgets asked (through <see cref="IWidgetUpdaterPort"/>) to redraw and to re-arm their refresh schedule, so
/// they never draw an outdated style.
/// </summary>
public sealed class WidgetAppearanceService(ISettings settings, IWidgetUpdaterPort updater)
{
    /// <summary>The saved choices, bounded; the defaults for anything that was never saved.</summary>
    public WidgetAppearanceSettings Handle(GetWidgetAppearanceQuery query) =>
        PureWidgetAppearanceSettings.Create(
            settings.GetString(WidgetSettingsKeys.BackgroundColor, "#1E1E1E"),
            settings.GetDouble(WidgetSettingsKeys.BackgroundOpacity, 1),
            settings.GetDouble(WidgetSettingsKeys.RefreshIntervalMinutes, 60),
            settings.GetString(WidgetSettingsKeys.AppleAppearance, "custom"));

    /// <summary>Stores the bounded choices, then refreshes the placed widgets and re-arms the schedule; returns what was stored.</summary>
    public async Task<WidgetAppearanceSettings> Handle(SaveWidgetAppearanceCommand command, CancellationToken ct = default)
    {
        var bounded = PureWidgetAppearanceSettings.Create(command.BackgroundColorHex, command.Opacity, command.RefreshIntervalMinutes, command.AppleAppearance);
        settings.SetString(WidgetSettingsKeys.BackgroundColor, bounded.BackgroundColorHex);
        settings.SetDouble(WidgetSettingsKeys.BackgroundOpacity, bounded.BackgroundOpacity);
        settings.SetDouble(WidgetSettingsKeys.RefreshIntervalMinutes, bounded.RefreshIntervalMinutes);
        settings.SetString(WidgetSettingsKeys.AppleAppearance, bounded.AppleAppearance);

        ct.ThrowIfCancellationRequested();
        await updater.RefreshWidgetsAsync();
        await updater.ScheduleAutoRefreshAsync();
        return bounded;
    }
}
