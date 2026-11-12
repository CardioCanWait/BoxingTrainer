using Ccw.Boxing.BoxingTrainer.Domain.Adaptation;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Adaptation;

/// <summary>In-memory <see cref="ITrainingProfilePort"/> for service tests; can be told to fail like a broken store.</summary>
internal sealed class InMemoryTrainingProfilePort : ITrainingProfilePort
{
    public AdaptationProfile? Stored { get; set; }

    public int SaveCalls { get; private set; }

    public UserDataStoreException? Failure { get; set; }

    public Task<AdaptationProfile?> LoadAsync(CancellationToken cancellationToken = default) =>
        Failure is null ? Task.FromResult(Stored) : Task.FromException<AdaptationProfile?>(Failure);

    public Task SaveAsync(AdaptationProfile profile, CancellationToken cancellationToken = default)
    {
        if (Failure is not null)
        {
            return Task.FromException(Failure);
        }

        SaveCalls++;
        Stored = profile;
        return Task.CompletedTask;
    }
}

/// <summary>Builders for adaptation test data.</summary>
internal static class AdaptationFixtures
{
    public static AdaptationProfile Profile() =>
        new(5.5, 105, 3.25, AdaptationDirection.Raise, AdaptationDirection.Lower, AdaptationDirection.Hold, 3, ["h1", "h2", "h3"]);
}
