namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>One finished workout in the history list: localized title, date and length line, and completion status.</summary>
/// <param name="Title">Localized objective name.</param>
/// <param name="Detail">Localized date and minutes line.</param>
/// <param name="Status">Localized status (completed or ended early).</param>
public sealed record HistoryRow(string Title, string Detail, string Status);
