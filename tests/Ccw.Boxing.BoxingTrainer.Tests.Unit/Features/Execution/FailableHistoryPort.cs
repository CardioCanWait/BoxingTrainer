using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.UserData;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>An <see cref="IWorkoutHistoryPort"/> backed by the in-memory history that can be switched to fail writes like a broken store.</summary>
internal sealed class FailableHistoryPort : IWorkoutHistoryPort
{
    private readonly InMemoryWorkoutHistoryPort _inner = new();

    public bool Failing { get; set; }

    public Task<IReadOnlyList<WorkoutHistoryEntry>> ListAsync(CancellationToken cancellationToken = default) => _inner.ListAsync(cancellationToken);

    public Task AppendAsync(WorkoutHistoryEntry entry, CancellationToken cancellationToken = default) =>
        Failing ? throw new UserDataStoreException(UserDataStoreError.Unavailable, "history store down") : _inner.AppendAsync(entry, cancellationToken);
}
