using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>A workout as a list or card entry: the localized title and summary line plus the plan that starts when the entry is chosen.</summary>
/// <param name="Title">Localized title.</param>
/// <param name="Subtitle">Localized summary line (rounds and minutes).</param>
/// <param name="Plan">The playable plan behind the entry.</param>
public sealed record WorkoutCard(string Title, string Subtitle, WorkoutPlan Plan);
