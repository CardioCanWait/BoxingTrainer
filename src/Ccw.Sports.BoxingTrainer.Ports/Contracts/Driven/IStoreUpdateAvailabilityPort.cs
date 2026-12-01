using Ccw.Sports.BoxingTrainer.Primitives.Features.AppUpdate;

namespace Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

/// <summary>Queries the app's originating store for the newest release currently available to this installation.</summary>
public interface IStoreUpdateAvailabilityPort
{
    /// <summary>Returns store-reported update information, or null when the store cannot confirm an available update.</summary>
    Task<StoreUpdateAvailability?> GetAvailableUpdateAsync(CancellationToken cancellationToken = default);
}
