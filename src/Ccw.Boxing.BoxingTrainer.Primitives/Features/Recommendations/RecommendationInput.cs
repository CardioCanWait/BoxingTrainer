using Ccw.Boxing.BoxingTrainer.Domain.Adaptation;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Primitives.Features.Recommendations;

/// <summary>Everything the recommender looks at, passed in as plain values so the logic stays pure: the user's preferences and adaptation profile, the full training history (any order) and the available curated workouts.</summary>
public sealed record RecommendationInput(
    UserPreferences Preferences,
    AdaptationProfile Profile,
    IReadOnlyList<WorkoutHistoryEntry> History,
    IReadOnlyList<CuratedWorkout> CuratedWorkouts);
