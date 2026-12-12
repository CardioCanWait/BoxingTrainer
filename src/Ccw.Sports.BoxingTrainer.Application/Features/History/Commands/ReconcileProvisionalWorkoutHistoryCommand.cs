using Ccw.Sports.BoxingTrainer.Domain.Execution;

namespace Ccw.Sports.BoxingTrainer.Application.Features.History.Commands;

/// <summary>Finalizes interrupted provisional history entries while preserving the entry for the workout currently executing in this process.</summary>
/// <param name="Checkpoint">The persisted recovery checkpoint, when one exists.</param>
/// <param name="ActiveHistoryEntryId">The active run's history id, independent of whether it has reached its first checkpoint.</param>
public sealed record ReconcileProvisionalWorkoutHistoryCommand(WorkoutCheckpoint? Checkpoint, string? ActiveHistoryEntryId);
