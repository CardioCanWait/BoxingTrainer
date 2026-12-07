using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>A compact Home workout card: localized title, short description, summary line, picture, the workout it opens and its place in the two-column grid.</summary>
/// <param name="Title">The localized workout or template name.</param>
/// <param name="Description">The localized one-line workout or template description.</param>
/// <param name="Summary">The localized rounds-and-minutes line.</param>
/// <param name="Image">The picture file shown on the card.</param>
/// <param name="Plan">The catalog workout the card opens in the Start Workout pop-up.</param>
/// <param name="Position">The card's place among the compact Home cards, counted from zero.</param>
public sealed record GoalCard(string Title, string Description, string Summary, string Image, WorkoutPlan Plan, int Position)
{
    private const int Columns = 2;

    /// <summary>The grid row the card is shown in.</summary>
    public int Row => Position / Columns;

    /// <summary>The grid column the card is shown in.</summary>
    public int Column => Position % Columns;
}
