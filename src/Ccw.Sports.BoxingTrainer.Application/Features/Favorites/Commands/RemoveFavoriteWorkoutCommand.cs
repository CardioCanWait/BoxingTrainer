namespace Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Commands;

/// <summary>Removes the favourite with the given favourite id. Handled by <c>FavoriteWorkoutsService</c>.</summary>
public sealed record RemoveFavoriteWorkoutCommand(string FavoriteId);
