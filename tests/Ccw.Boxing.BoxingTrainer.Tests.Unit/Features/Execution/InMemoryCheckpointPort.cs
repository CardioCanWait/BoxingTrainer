using Ccw.Boxing.BoxingTrainer.Domain.Execution;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Boxing.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>In-memory <see cref="IWorkoutCheckpointPort"/> single slot that records every save and clear and can be told to fail like a broken store.</summary>
internal sealed class InMemoryCheckpointPort : IWorkoutCheckpointPort
{
    private readonly object _lock = new();
    private readonly List<WorkoutCheckpoint> _saves = [];

    public WorkoutCheckpoint? Stored { get; set; }

    public int ClearCalls { get; private set; }

    public bool Failing { get; set; }

    public IReadOnlyList<WorkoutCheckpoint> Saves
    {
        get
        {
            lock (_lock)
            {
                return [.. _saves];
            }
        }
    }

    public Task<WorkoutCheckpoint?> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Stored);

    public Task SaveAsync(WorkoutCheckpoint checkpoint, CancellationToken cancellationToken = default)
    {
        if (Failing)
        {
            throw new UserDataStoreException(UserDataStoreError.Unavailable, "checkpoint store down");
        }

        lock (_lock)
        {
            _saves.Add(checkpoint);
            Stored = checkpoint;
        }

        return Task.CompletedTask;
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            ClearCalls++;
            Stored = null;
        }

        return Task.CompletedTask;
    }
}
