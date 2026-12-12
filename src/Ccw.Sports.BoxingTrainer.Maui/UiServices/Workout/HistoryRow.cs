using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>One localized history item, including its exact started plan and observable favorite state for the history star action.</summary>
public partial class HistoryRow(string title, string detail, string status, WorkoutPlan? plan, string? favoriteId) : ObservableObject
{
    /// <summary>Localized objective title.</summary>
    public string Title { get; } = title;

    /// <summary>Localized workout date and duration.</summary>
    public string Detail { get; } = detail;

    /// <summary>Localized completion status.</summary>
    public string Status { get; } = status;

    /// <summary>The exact plan started, or null for a legacy history item.</summary>
    public WorkoutPlan? Plan { get; } = plan;

    /// <summary>Whether this history item has a plan snapshot that can be favorited.</summary>
    public bool HasPlan => Plan is not null;

    /// <summary>The favorite storing this plan, when present.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FavoriteGlyph))]
    [NotifyPropertyChangedFor(nameof(FavoriteAccessibilityName))]
    private string? favoriteId = favoriteId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanToggleFavorite))]
    private bool isFavoriteChanging;

    /// <summary>The star glyph shown on this history item.</summary>
    public string FavoriteGlyph => FavoriteId is null ? "☆" : "★";

    /// <summary>Localized accessible action for the star.</summary>
    public string FavoriteAccessibilityName => FavoriteId is null ? AppResources.FavoriteAddButton : AppResources.FavoriteRemoveButton;

    /// <summary>Whether the favorite action can run at this moment.</summary>
    public bool CanToggleFavorite => HasPlan && !IsFavoriteChanging;
}
