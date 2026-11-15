namespace Ccw.Sports.BoxingTrainer.Application.Features.History.Queries;

/// <summary>Asks for the recorded sessions, newest first; <paramref name="Limit"/> caps how many are returned (null = all). Handled by <c>WorkoutHistoryService</c>.</summary>
public sealed record GetWorkoutHistoryQuery(int? Limit = null);
