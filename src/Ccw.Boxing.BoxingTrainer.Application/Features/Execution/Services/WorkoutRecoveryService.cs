using Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Queries;
using Ccw.Boxing.BoxingTrainer.Domain.Execution;
using Ccw.Boxing.BoxingTrainer.Ports.Contracts.Driven;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Services;

/// <summary>
/// Lets the app find out whether a workout was cut short (the stored checkpoint) so it can offer to continue it with
/// <see cref="StartWorkoutCommand.ResumeFrom"/>, or throw the checkpoint away when the user declines. Persistence is the
/// <see cref="IWorkoutCheckpointPort"/>.
/// </summary>
public sealed class WorkoutRecoveryService(IWorkoutCheckpointPort checkpoints)
{
    /// <summary>The checkpoint of a workout that was cut short, or null.</summary>
    public Task<WorkoutCheckpoint?> Handle(GetPendingCheckpointQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        return checkpoints.LoadAsync(cancellationToken);
    }

    /// <summary>Removes the stored checkpoint.</summary>
    /// <exception cref="Ccw.Boxing.BoxingTrainer.Domain.UserData.UserDataStoreException">The checkpoint cannot be cleared.</exception>
    public Task Handle(DiscardCheckpointCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return checkpoints.ClearAsync(cancellationToken);
    }
}
