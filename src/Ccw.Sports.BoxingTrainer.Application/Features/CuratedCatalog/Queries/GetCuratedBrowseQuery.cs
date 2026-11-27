namespace Ccw.Sports.BoxingTrainer.Application.Features.CuratedCatalog.Queries;

/// <summary>Asks for the curated workouts of the user's sports, or of every sport. Handled by <c>CuratedBrowseService</c>.</summary>
public sealed record GetCuratedBrowseQuery(bool ShowAllSports);
