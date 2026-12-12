namespace Ccw.Sports.BoxingTrainer.Application.Features.History.Queries;

/// <summary>Asks for finalized sessions, newest first; <paramref name="Limit"/> caps how many are returned (null = all). Provisional entries are included only when explicitly requested for recovery.</summary>
public sealed record GetWorkoutHistoryQuery(int? Limit = null, bool IncludeProvisional = false);
