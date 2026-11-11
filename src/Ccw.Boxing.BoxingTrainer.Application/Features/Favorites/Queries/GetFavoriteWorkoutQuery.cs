namespace Ccw.Boxing.BoxingTrainer.Application.Features.Favorites.Queries;

/// <summary>Asks for one favourite workout by favourite id (null result when there is none). Handled by <c>FavoriteWorkoutsLookupService</c>.</summary>
public sealed record GetFavoriteWorkoutQuery(string FavoriteId);
