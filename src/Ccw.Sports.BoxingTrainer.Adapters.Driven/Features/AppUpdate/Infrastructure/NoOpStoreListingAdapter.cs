using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.AppUpdate.Infrastructure;

/// <summary>Default <see cref="IStoreListingPort"/> for heads whose platform composition root registers no store: it opens nothing and reports false.</summary>
public sealed class NoOpStoreListingAdapter : IStoreListingPort
{
    /// <inheritdoc />
    public Task<bool> OpenAppListingAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);
}
