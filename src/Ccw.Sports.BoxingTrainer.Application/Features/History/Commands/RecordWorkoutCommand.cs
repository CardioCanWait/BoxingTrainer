using Ccw.Sports.BoxingTrainer.Domain.UserData;

namespace Ccw.Sports.BoxingTrainer.Application.Features.History.Commands;

/// <summary>Records a finished (or abandoned) training session in the history; recording the same entry id again replaces it. Handled by <c>WorkoutHistoryService</c>.</summary>
public sealed record RecordWorkoutCommand(WorkoutHistoryEntry Entry);
