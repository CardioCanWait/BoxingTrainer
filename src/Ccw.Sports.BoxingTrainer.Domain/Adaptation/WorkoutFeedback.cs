using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Adaptation;

/// <summary>
/// The user's answers to the three post-workout questions: physical exertion on a 1 to 10 scale (the survey offers three positions, see <see cref="FromEffort"/>), how the command pace felt and how difficult the
/// combinations were. <see cref="HistoryEntryId"/> links the answers to the recorded session (<c>WorkoutHistoryEntry.Id</c>) so submitting the same
/// feedback twice is recognised and applied once. Validated on construction; an instance is always valid. Consumed by the adaptation logic, which turns it
/// into small, independent changes of the <see cref="AdaptationProfile"/>.
/// </summary>
public sealed record WorkoutFeedback
{
    /// <summary>Lowest exertion rating.</summary>
    public const int MinExertion = 1;

    /// <summary>Highest exertion rating.</summary>
    public const int MaxExertion = 10;

    /// <summary>Exertion an <see cref="EffortFeedback.Easy"/> answer stands for (clearly below the "about right" band, so the intensity rises).</summary>
    public const int EasyExertion = 3;

    /// <summary>Exertion an <see cref="EffortFeedback.Right"/> answer stands for (the middle of the "about right" band, so the intensity holds).</summary>
    public const int RightExertion = 7;

    /// <summary>Exertion an <see cref="EffortFeedback.TooHard"/> answer stands for (maximal, so the intensity drops).</summary>
    public const int TooHardExertion = 10;

    /// <summary>Creates feedback; throws <see cref="DomainValidationException"/> for a blank session id, an exertion outside 1 to 10 or undefined enum values.</summary>
    public WorkoutFeedback(string historyEntryId, int exertion, PacingFeedback pacing, DifficultyFeedback difficulty)
    {
        if (string.IsNullOrWhiteSpace(historyEntryId))
        {
            throw new DomainValidationException("historyEntryId must not be blank.");
        }

        if (exertion is < MinExertion or > MaxExertion)
        {
            throw new DomainValidationException($"exertion must be between {MinExertion} and {MaxExertion} but was {exertion}.");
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
        Exertion = exertion;
        Pacing = pacing;
        Difficulty = difficulty;
    }

    /// <summary>Creates feedback from the three-position effort answer by mapping it to <see cref="EasyExertion"/>, <see cref="RightExertion"/> or <see cref="TooHardExertion"/>; throws <see cref="DomainValidationException"/> like the constructor.</summary>
    public static WorkoutFeedback FromEffort(string historyEntryId, EffortFeedback effort, PacingFeedback pacing, DifficultyFeedback difficulty) =>
        new(historyEntryId, effort switch
        {
            EffortFeedback.Easy => EasyExertion,
            EffortFeedback.Right => RightExertion,
            EffortFeedback.TooHard => TooHardExertion,
            _ => throw new DomainValidationException($"effort has an undefined value '{effort}'."),
        }, pacing, difficulty);

    /// <summary>Id of the history entry (finished session) the answers belong to.</summary>
    public string HistoryEntryId { get; }

    /// <summary>Perceived physical exertion, 1 (effortless) to 10 (maximal).</summary>
    public int Exertion { get; }

    /// <summary>How the pace of the commands felt.</summary>
    public PacingFeedback Pacing { get; }

    /// <summary>How difficult the combinations were.</summary>
    public DifficultyFeedback Difficulty { get; }
}
