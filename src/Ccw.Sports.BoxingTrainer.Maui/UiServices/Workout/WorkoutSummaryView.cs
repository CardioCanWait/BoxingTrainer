namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>The ready-to-show texts of the workout summary page: the goal with its explanation, an overview line and the blocks in running order.</summary>
/// <param name="GoalLine">"Goal: Power" in the user's language.</param>
/// <param name="GoalExplanation">One plain sentence saying what the goal means.</param>
/// <param name="Overview">Equipment mode, number of rounds and total minutes.</param>
/// <param name="Blocks">Warm-up, rounds and cooldown in running order.</param>
public sealed record WorkoutSummaryView(string GoalLine, string GoalExplanation, string Overview, IReadOnlyList<SummaryBlockView> Blocks);

/// <summary>One warm-up, round or cooldown as shown on the summary page.</summary>
/// <param name="Title">Block heading with its length, for example "Round 1 · 3:00".</param>
/// <param name="Focus">"Focus: Speed" when the block trains something other than the goal; otherwise <see langword="null"/>.</param>
/// <param name="Intervals">The repeating work/rest structure line, or <see langword="null"/> when the block has none.</param>
/// <param name="Drills">The drills of the block in order.</param>
/// <param name="Rest">The break that follows the block, or <see langword="null"/> when there is none.</param>
public sealed record SummaryBlockView(string Title, string? Focus, string? Intervals, IReadOnlyList<SummaryDrillView> Drills, string? Rest)
{
    /// <summary>Whether a focus line is shown.</summary>
    public bool HasFocus => Focus is not null;

    /// <summary>Whether an interval line is shown.</summary>
    public bool HasIntervals => Intervals is not null;

    /// <summary>Whether a rest line is shown.</summary>
    public bool HasRest => Rest is not null;
}

/// <summary>One drill as shown on the summary page: the combination with any repeat count, delivery description and optional finisher label.</summary>
/// <param name="Techniques">The localized technique names in order, optionally followed by a repeat count, for example "Jab – Cross ×3".</param>
/// <param name="Description">How the coach delivers the drill, with its cadence or length.</param>
/// <param name="FinisherLabel">"Finisher" for an all-out last drill; otherwise <see langword="null"/>.</param>
public sealed record SummaryDrillView(string Techniques, string Description, string? FinisherLabel)
{
    /// <summary>Whether there are technique names to show; the entry counting a round's called combinations has none.</summary>
    public bool HasTechniques => Techniques.Length > 0;

    /// <summary>Whether the summary should show a delivery or repetition description under the technique sequence.</summary>
    public bool HasDescription => Description.Length > 0;

    /// <summary>Whether the finisher label is shown.</summary>
    public bool IsFinisher => FinisherLabel is not null;
}
