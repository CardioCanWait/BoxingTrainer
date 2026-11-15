using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Adaptation;

/// <summary>
/// What the app has learned about the user so far, as three independent dials that workout generation and recommendation read:
/// <see cref="Intensity"/> (1 to 10, the overall effort to prescribe), <see cref="PacePercent"/> (how fast commands are given, percent of the nominal
/// pace) and <see cref="Complexity"/> (1 to 10, how demanding the combinations are). Each dial moves only through the adaptation logic, in small steps, and
/// never leaves its range. Also remembers the direction of the last push per dial (for oscillation damping), how many sessions of feedback were applied and
/// the ids of the most recent sessions whose feedback was applied (so re-submitting any of them is idempotent). A new user starts at <see cref="Starter"/>. Values are kept at two decimals so
/// they round-trip through storage exactly; instances are validated on construction and persisted through <c>ITrainingProfilePort</c>.
/// </summary>
public sealed record AdaptationProfile : IEquatable<AdaptationProfile>
{
    /// <summary>How many applied session ids are remembered; older ones are forgotten (a session that old cannot be re-submitted by the app).</summary>
    public const int MaxRememberedFeedbackEntries = 50;

    /// <summary>Lowest intensity and complexity.</summary>
    public const double MinLevel = 1;

    /// <summary>Highest intensity and complexity.</summary>
    public const double MaxLevel = 10;

    /// <summary>Slowest adapted command pace, percent of nominal.</summary>
    public const double MinPacePercent = 70;

    /// <summary>Fastest adapted command pace, percent of nominal.</summary>
    public const double MaxPacePercent = 130;

    /// <summary>Creates a profile; throws <see cref="DomainValidationException"/> for a non-finite or out-of-range dial, a negative session count or an undefined direction.</summary>
    public AdaptationProfile(
        double intensity,
        double pacePercent,
        double complexity,
        AdaptationDirection lastIntensityDirection = AdaptationDirection.Hold,
        AdaptationDirection lastPaceDirection = AdaptationDirection.Hold,
        AdaptationDirection lastComplexityDirection = AdaptationDirection.Hold,
        int feedbackCount = 0,
        IEnumerable<string>? appliedFeedbackEntryIds = null)
    {
        Intensity = Dial(intensity, MinLevel, MaxLevel, nameof(intensity));
        PacePercent = Dial(pacePercent, MinPacePercent, MaxPacePercent, nameof(pacePercent));
        Complexity = Dial(complexity, MinLevel, MaxLevel, nameof(complexity));
        LastIntensityDirection = Direction(lastIntensityDirection, nameof(lastIntensityDirection));
        LastPaceDirection = Direction(lastPaceDirection, nameof(lastPaceDirection));
        LastComplexityDirection = Direction(lastComplexityDirection, nameof(lastComplexityDirection));
        FeedbackCount = feedbackCount >= 0 ? feedbackCount : throw new DomainValidationException("feedbackCount must not be negative.");
        var ids = ImmutableLists.Snapshot(appliedFeedbackEntryIds ?? [], nameof(appliedFeedbackEntryIds), requireNonEmpty: false)
            .Select(id => string.IsNullOrWhiteSpace(id) ? throw new DomainValidationException("appliedFeedbackEntryIds must not contain blank ids.") : id.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();
        AppliedFeedbackEntryIds = [.. ids.Skip(Math.Max(0, ids.Count - MaxRememberedFeedbackEntries))];
    }

    /// <summary>The profile of a user without any feedback: a moderate, low-complexity session at the nominal pace.</summary>
    public static AdaptationProfile Starter { get; } = new(intensity: 4, pacePercent: 100, complexity: 2);

    /// <summary>Overall effort to prescribe, 1 to 10.</summary>
    public double Intensity { get; }

    /// <summary>Command pace, percent of the nominal pace (100 = as planned).</summary>
    public double PacePercent { get; }

    /// <summary>Demand of the combinations, 1 to 10.</summary>
    public double Complexity { get; }

    /// <summary>Direction the intensity was last pushed.</summary>
    public AdaptationDirection LastIntensityDirection { get; }

    /// <summary>Direction the pace was last pushed.</summary>
    public AdaptationDirection LastPaceDirection { get; }

    /// <summary>Direction the complexity was last pushed.</summary>
    public AdaptationDirection LastComplexityDirection { get; }

    /// <summary>How many sessions of feedback have been applied.</summary>
    public int FeedbackCount { get; }

    /// <summary>Ids of the history entries whose feedback was applied, oldest first, at most <see cref="MaxRememberedFeedbackEntries"/>.</summary>
    public ImmutableArray<string> AppliedFeedbackEntryIds { get; }

    /// <summary>True when the feedback of the given history entry was already applied (and is still remembered).</summary>
    public bool HasApplied(string historyEntryId) => AppliedFeedbackEntryIds.Contains(historyEntryId, StringComparer.Ordinal);

    /// <inheritdoc />
    public bool Equals(AdaptationProfile? other) =>
        other is not null
        && Intensity == other.Intensity && PacePercent == other.PacePercent && Complexity == other.Complexity
        && LastIntensityDirection == other.LastIntensityDirection && LastPaceDirection == other.LastPaceDirection
        && LastComplexityDirection == other.LastComplexityDirection && FeedbackCount == other.FeedbackCount
        && ImmutableLists.SequenceEqual(AppliedFeedbackEntryIds, other.AppliedFeedbackEntryIds);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(Intensity, PacePercent, Complexity, LastIntensityDirection, LastPaceDirection, LastComplexityDirection, FeedbackCount,
            ImmutableLists.Hash(AppliedFeedbackEntryIds));

    private static double Dial(double value, double min, double max, string name)
    {
        if (!double.IsFinite(value) || value < min || value > max)
        {
            throw new DomainValidationException($"{name} must be between {min} and {max} but was {value}.");
        }

        return Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }

    private static AdaptationDirection Direction(AdaptationDirection value, string name) =>
        Enum.IsDefined(value) ? value : throw new DomainValidationException($"{name} has an undefined value '{value}'.");
}
