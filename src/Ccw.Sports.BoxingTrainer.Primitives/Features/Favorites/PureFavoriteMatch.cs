using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Favorites;

/// <summary>Finds which saved favorite (if any) holds a given plan, so lists can show the star as set and toggle it off again.</summary>
public static class PureFavoriteMatch
{
    /// <summary>Returns the id of the favorite whose plan equals <paramref name="plan"/>, or <see langword="null"/> when the plan is not saved.</summary>
    public static string? FavoriteIdFor(IEnumerable<FavoriteWorkout> favorites, WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(favorites);
        ArgumentNullException.ThrowIfNull(plan);
        return favorites.FirstOrDefault(f => f.Plan == plan)?.Id;
    }
}
