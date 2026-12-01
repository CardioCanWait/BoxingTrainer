using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.AppUpdate.Infrastructure;

/// <summary>Default store update availability adapter for heads that do not provide a store-specific check.</summary>
public sealed class NoOpStoreUpdateAvailabilityAdapter : IStoreUpdateAvailabilityPort
{
    /// <inheritdoc />
    public Task<StoreUpdateAvailability?> GetAvailableUpdateAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<StoreUpdateAvailability?>(null);
    }
}
