using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Adaptation;

/// <summary>
/// The general settings the post-workout answers adjust, used by workouts started or built afterwards: <see cref="PacePercent"/> (the pace a workout starts
/// at, in hundredths of the normal pace, which Faster and Slower then change) and <see cref="ComboLengthStep"/> (how much longer or shorter than the level's
/// normal the called combinations of a newly built workout may be). Also remembers the ids of the most recent sessions whose feedback was applied, so
/// re-submitting any of them changes nothing. A new user starts at <see cref="Starter"/>. Validated on construction and persisted through
/// <c>ITrainingProfilePort</c>.
/// </summary>
public sealed record AdaptationProfile : IEquatable<AdaptationProfile>
{
    /// <summary>How many applied session ids are remembered; older ones are forgotten (a session that old cannot be re-submitted by the app).</summary>
    public const int MaxRememberedFeedbackEntries = 50;

    /// <summary>The slowest pace a workout can start at, the same as the slowest pace a workout can run at.</summary>
    public const int MinPacePercent = PaceAdjustment.MinPacePercent;

    /// <summary>Creates a profile; throws <see cref="DomainValidationException"/> for a pace or combination step outside its range or a blank session id.</summary>
    public AdaptationProfile(int pacePercent, int comboLengthStep, IEnumerable<string>? appliedFeedbackEntryIds = null)
    {
        PacePercent = Guard.InRange(pacePercent, MinPacePercent, int.MaxValue, nameof(pacePercent));
        ComboLengthStep = Guard.InRange(comboLengthStep, GenerationOptions.MinComboLengthStep, GenerationOptions.MaxComboLengthStep, nameof(comboLengthStep));
        var ids = ImmutableLists.Snapshot(appliedFeedbackEntryIds ?? [], nameof(appliedFeedbackEntryIds), requireNonEmpty: false)
            .Select(id => string.IsNullOrWhiteSpace(id) ? throw new DomainValidationException("appliedFeedbackEntryIds must not contain blank ids.") : id.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();
        AppliedFeedbackEntryIds = [.. ids.Skip(Math.Max(0, ids.Count - MaxRememberedFeedbackEntries))];
    }

    /// <summary>The settings of a user without any feedback: the normal pace and the level's normal combinations.</summary>
    public static AdaptationProfile Starter { get; } = new(pacePercent: 100, comboLengthStep: 0);

    /// <summary>Pace a workout starts at, in hundredths of the normal pace (100 = 1.0×).</summary>
    public int PacePercent { get; }

    /// <summary>Punches added to (or taken from) the longest combination a newly built workout calls.</summary>
    public int ComboLengthStep { get; }

    /// <summary>Ids of the history entries whose feedback was applied, oldest first, at most <see cref="MaxRememberedFeedbackEntries"/>.</summary>
    public ImmutableArray<string> AppliedFeedbackEntryIds { get; }

    /// <summary>True when the feedback of the given history entry was already applied (and is still remembered).</summary>
    public bool HasApplied(string historyEntryId) => AppliedFeedbackEntryIds.Contains(historyEntryId, StringComparer.Ordinal);

    /// <inheritdoc />
    public bool Equals(AdaptationProfile? other) =>
        other is not null
        && PacePercent == other.PacePercent && ComboLengthStep == other.ComboLengthStep
        && ImmutableLists.SequenceEqual(AppliedFeedbackEntryIds, other.AppliedFeedbackEntryIds);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(PacePercent, ComboLengthStep, ImmutableLists.Hash(AppliedFeedbackEntryIds));
}
