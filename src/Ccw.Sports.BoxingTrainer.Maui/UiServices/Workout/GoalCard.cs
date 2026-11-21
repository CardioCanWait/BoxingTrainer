using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>A compact goal card of the home screen: localized title, one-line description, summary line, picture and the workout it starts.</summary>
/// <param name="Title">The localized goal name.</param>
/// <param name="Description">The localized one-line description of the goal.</param>
/// <param name="Summary">The localized rounds-and-minutes line.</param>
/// <param name="Image">The picture file shown on the card.</param>
/// <param name="Plan">The workout the card opens in the Start Workout pop-up.</param>
public sealed record GoalCard(string Title, string Description, string Summary, string Image, WorkoutPlan Plan);
