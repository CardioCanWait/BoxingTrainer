using Ccw.Sports.BoxingTrainer.Domain.Execution;

namespace Ccw.Sports.BoxingTrainer.Application.Features.History.Commands;

/// <summary>Finalizes interrupted provisional history entries while preserving the entry for a workout still running in this process.</summary>
/// <param name="Checkpoint">The persisted recovery checkpoint, when one exists.</param>
/// <param name="WorkoutIsRunning">Whether the checkpoint belongs to a run still active in this process.</param>
public sealed record ReconcileProvisionalWorkoutHistoryCommand(WorkoutCheckpoint? Checkpoint, bool WorkoutIsRunning);
