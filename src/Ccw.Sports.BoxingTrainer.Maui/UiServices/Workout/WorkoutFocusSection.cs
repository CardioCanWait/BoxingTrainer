using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>One focus section in Workouts, with authored plans and the recipe used to generate another plan in that same focus.</summary>
public sealed record WorkoutFocusSection(WorkoutObjective Objective, string Heading, string Description, string TemplateId, bool CanGenerate, IReadOnlyList<WorkoutRow> Workouts);
