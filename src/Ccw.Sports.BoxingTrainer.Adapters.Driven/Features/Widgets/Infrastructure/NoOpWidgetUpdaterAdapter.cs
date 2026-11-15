using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driving;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.Widgets.Infrastructure;

/// <summary>Default <see cref="IWidgetUpdaterPort"/> for heads without widgets: refreshing and scheduling do nothing. The Android and iOS heads replace it with their platform adapters.</summary>
public sealed class NoOpWidgetUpdaterAdapter : IWidgetUpdaterPort
{
    /// <inheritdoc />
    public Task RefreshWidgetsAsync() => Task.CompletedTask;

    /// <inheritdoc />
    public Task ScheduleAutoRefreshAsync() => Task.CompletedTask;
}
