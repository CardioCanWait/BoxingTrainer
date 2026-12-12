using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>In-memory <see cref="IWorkoutCheckpointPort"/> single slot that records every save and clear and can be told to fail like a broken store.</summary>
internal sealed class InMemoryCheckpointPort : IWorkoutCheckpointPort
{
    private readonly object _lock = new();
    private readonly List<WorkoutCheckpoint> _saves = [];

    public WorkoutCheckpoint? Stored { get; set; }

    public int ClearCalls { get; private set; }

    public bool Failing { get; set; }

    public bool LoadFailing { get; set; }

    /// <summary>When set, a save completes only after the returned task.</summary>
    public Func<Task>? SaveDelay { get; set; }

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

    public Task<WorkoutCheckpoint?> LoadAsync(CancellationToken cancellationToken = default) =>
        LoadFailing ? Task.FromException<WorkoutCheckpoint?>(new UserDataStoreException(UserDataStoreError.Unavailable, "checkpoint store unavailable"))
            : Task.FromResult(Stored);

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

        return SaveDelay?.Invoke() ?? Task.CompletedTask;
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
