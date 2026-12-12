using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// A workout list row (curated or favorite): localized title and summary, the plan that starts when the row is chosen, and the id of the saved favorite
/// holding the plan (empty when it is not saved), which drives the star shown on the row.
/// </summary>
public partial class WorkoutRow(string title, string subtitle, WorkoutPlan plan, string? favoriteId) : ObservableObject
{
    /// <summary>Localized title.</summary>
    public string Title { get; } = title;

    /// <summary>Localized summary line.</summary>
    public string Subtitle { get; } = subtitle;

    /// <summary>The plan behind the row.</summary>
    public WorkoutPlan Plan { get; } = plan;

    /// <summary>Id of the favorite that holds the plan, or <see langword="null"/>.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFavorite))]
    [NotifyPropertyChangedFor(nameof(FavoriteGlyph))]
    [NotifyPropertyChangedFor(nameof(FavoriteAccessibilityName))]
    private string? favoriteId = favoriteId;

    /// <summary>Whether a favorite change is being saved for this row.</summary>
    [ObservableProperty]
    private bool isFavoriteChanging;

    /// <summary>Whether the plan is saved as a favorite.</summary>
    public bool IsFavorite => FavoriteId is not null;

    /// <summary>The star glyph shown on the row: filled when saved.</summary>
    public string FavoriteGlyph => IsFavorite ? "★" : "☆";

    /// <summary>The localized action announced for the star button, matching whether this workout is currently saved.</summary>
    public string FavoriteAccessibilityName => IsFavorite ? AppResources.FavoriteRemoveButton : AppResources.FavoriteAddButton;
}
