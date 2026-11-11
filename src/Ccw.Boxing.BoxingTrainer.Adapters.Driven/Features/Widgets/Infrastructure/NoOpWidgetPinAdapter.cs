using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Boxing.BoxingTrainer.Adapters.Driven.Features.Widgets.Infrastructure;

/// <summary>Default <see cref="IWidgetPinPort"/> for heads whose platform cannot pin widgets from the app (iOS, desktop): pinning is reported as unsupported and every request is declined. The Android head replaces it with the real adapter.</summary>
public sealed class NoOpWidgetPinAdapter : IWidgetPinPort
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public Task<bool> RequestPinAsync(string widgetKind, CancellationToken cancellationToken = default) => Task.FromResult(false);
}
