using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Adaptation;

/// <summary>
/// The user's answers to the two post-workout questions: how the command pace felt and how complex the combinations were. <see cref="HistoryEntryId"/> links
/// the answers to the recorded session (<c>WorkoutHistoryEntry.Id</c>) so submitting the same feedback twice is recognised and applied once. Validated on
/// construction; an instance is always valid. Consumed by the adaptation logic, which turns it into small changes of the <see cref="AdaptationProfile"/>.
/// </summary>
public sealed record WorkoutFeedback
{
    /// <summary>Creates feedback; throws <see cref="DomainValidationException"/> for a blank session id or undefined enum values.</summary>
    public WorkoutFeedback(string historyEntryId, PacingFeedback pacing, DifficultyFeedback difficulty)
    {
        if (string.IsNullOrWhiteSpace(historyEntryId))
        {
            throw new DomainValidationException("historyEntryId must not be blank.");
        }

        if (!Enum.IsDefined(pacing))
        {
            throw new DomainValidationException($"pacing has an undefined value '{pacing}'.");
        }

        if (!Enum.IsDefined(difficulty))
        {
            throw new DomainValidationException($"difficulty has an undefined value '{difficulty}'.");
        }

        HistoryEntryId = historyEntryId.Trim();
        Pacing = pacing;
        Difficulty = difficulty;
    }

    /// <summary>Id of the history entry (finished session) the answers belong to.</summary>
    public string HistoryEntryId { get; }

    /// <summary>How the pace of the commands felt.</summary>
    public PacingFeedback Pacing { get; }

    /// <summary>How complex the combinations were.</summary>
    public DifficultyFeedback Difficulty { get; }
}
