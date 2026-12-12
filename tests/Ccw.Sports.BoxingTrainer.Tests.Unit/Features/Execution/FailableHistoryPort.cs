using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>An <see cref="IWorkoutHistoryPort"/> backed by the in-memory history that can be switched to fail writes like a broken store.</summary>
internal sealed class FailableHistoryPort : IWorkoutHistoryPort
{
    private readonly InMemoryWorkoutHistoryPort _inner = new();

    public bool Failing { get; set; }

    public bool ReadFailing { get; set; }

    public int ReadCalls { get; private set; }

    public int AppendCalls { get; private set; }

    public int? FailReadOnCall { get; set; }

    public int? FailAppendOnCall { get; set; }

    public Task<IReadOnlyList<WorkoutHistoryEntry>> ListAsync(CancellationToken cancellationToken = default)
    {
        ReadCalls++;
        return ReadFailing || ReadCalls == FailReadOnCall
            ? throw new UserDataStoreException(UserDataStoreError.Unavailable, "history store unavailable")
            : _inner.ListAsync(cancellationToken);
    }

    public Task AppendAsync(WorkoutHistoryEntry entry, CancellationToken cancellationToken = default)
    {
        AppendCalls++;
        return Failing || AppendCalls == FailAppendOnCall
            ? throw new UserDataStoreException(UserDataStoreError.Unavailable, "history store down")
            : _inner.AppendAsync(entry, cancellationToken);
    }
}
