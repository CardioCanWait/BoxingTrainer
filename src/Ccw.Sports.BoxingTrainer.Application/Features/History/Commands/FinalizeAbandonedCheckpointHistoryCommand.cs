using Ccw.Sports.BoxingTrainer.Domain.Execution;

namespace Ccw.Sports.BoxingTrainer.Application.Features.History.Commands;

/// <summary>Ends the provisional history entry of a workout checkpoint the user declined or that cannot be resumed, using the checkpoint's last saved time, elapsed training time and pace.</summary>
/// <param name="Checkpoint">The abandoned checkpoint; one that names no history entry changes nothing.</param>
public sealed record FinalizeAbandonedCheckpointHistoryCommand(WorkoutCheckpoint Checkpoint);
