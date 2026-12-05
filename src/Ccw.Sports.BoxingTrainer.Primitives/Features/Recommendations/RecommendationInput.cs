using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Recommendations;

/// <summary>Everything the recommender looks at, passed in as plain values so the logic stays pure: the user's preferences, the full training history (any order) and the available curated workouts.</summary>
public sealed record RecommendationInput(
    UserPreferences Preferences,
    IReadOnlyList<WorkoutHistoryEntry> History,
    IReadOnlyList<CuratedWorkout> CuratedWorkouts);
