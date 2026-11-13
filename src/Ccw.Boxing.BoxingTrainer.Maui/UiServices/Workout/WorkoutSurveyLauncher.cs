using Ccw.Boxing.BoxingTrainer.Maui.UiServices.Navigation;

namespace Ccw.Boxing.BoxingTrainer.Maui.UiServices.Workout;

/// <summary>
/// The hand-off from a finished workout to the post-workout survey, the counterpart of <see cref="WorkoutLaunchService"/>: it remembers which recorded session the
/// answers belong to and opens the survey page, which takes that id when it appears. Without a remembered session the survey has nothing to attach answers to,
/// so it closes itself.
/// </summary>
public sealed class WorkoutSurveyLauncher(AppNavigationService navigation)
{
    private string? _pendingEntryId;

    /// <summary>Remembers the session and replaces the finished workout screen with the survey.</summary>
    public Task OpenAsync(string historyEntryId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(historyEntryId);
        _pendingEntryId = historyEntryId;
        return navigation.NavigateToSurveyAsync();
    }

    /// <summary>Returns the remembered session id and forgets it; null when there is none.</summary>
    public string? Take()
    {
        var id = _pendingEntryId;
        _pendingEntryId = null;
        return id;
    }
}
