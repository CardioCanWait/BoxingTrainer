using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;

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
    /// <summary>The feedback service over empty in-memory stores, for screens and services that only read the settings.</summary>
    public static FeedbackAdaptationService Service() => new(new InMemoryTrainingProfilePort(), new InMemoryWorkoutHistoryPort());

    /// <summary>The feedback service whose stored settings start workouts at <paramref name="startingPace"/>.</summary>
    public static FeedbackAdaptationService Service(int startingPace) =>
        new(new InMemoryTrainingProfilePort { Stored = new AdaptationProfile(startingPace, 0) }, new InMemoryWorkoutHistoryPort());

    public static AdaptationProfile Profile() => new(90, -1, ["h1", "h2", "h3"]);
}
