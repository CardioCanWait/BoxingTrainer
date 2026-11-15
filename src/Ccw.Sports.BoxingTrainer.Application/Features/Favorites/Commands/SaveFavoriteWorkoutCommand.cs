using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Favorites.Commands;

/// <summary>Saves the exact workout as a favourite, optionally under a user-chosen name. Saving a plan that is already a favourite changes nothing. Handled by <c>FavoriteWorkoutsService</c>.</summary>
public sealed record SaveFavoriteWorkoutCommand(WorkoutPlan Plan, string? Name = null);
