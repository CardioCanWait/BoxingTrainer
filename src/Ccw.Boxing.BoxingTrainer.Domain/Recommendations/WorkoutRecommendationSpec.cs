using System.Collections.Immutable;
using Ccw.Boxing.BoxingTrainer.Domain.Adaptation;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Recommendations;

/// <summary>
/// A description of the workout that should be recommended, independent of how it is produced: sport and ruleset, objective, level, training mode, the
/// adapted intensity, complexity and command pace (whole numbers derived from the <see cref="AdaptationProfile"/>), the round structure and the techniques
/// that must never be used. A workout generator realises it; a curated workout can be matched against it. Validated on construction; an instance is always valid.
/// </summary>
public sealed record WorkoutRecommendationSpec : IEquatable<WorkoutRecommendationSpec>
{
    /// <summary>Creates a specification; throws <see cref="DomainValidationException"/> when an invariant is violated.</summary>
    public WorkoutRecommendationSpec(
        CombatSport sport,
        string rulesetId,
        WorkoutObjective objective,
        SkillLevel skillLevel,
        TrainingMode trainingMode,
        int intensity,
        int complexity,
        int pacePercent,
        int roundCount,
        TimeSpan roundDuration,
        TimeSpan restDuration,
        IEnumerable<string>? excludedTechniqueIds = null)
    {
        Sport = Guard.Defined(sport, nameof(sport));
        RulesetId = Guard.NotBlank(rulesetId, nameof(rulesetId)).Trim();
        Objective = Guard.Defined(objective, nameof(objective));
        SkillLevel = Guard.Defined(skillLevel, nameof(skillLevel));
        TrainingMode = Guard.Defined(trainingMode, nameof(trainingMode));
        Intensity = Guard.InRange(intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty, nameof(intensity));
        Complexity = Guard.InRange(complexity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty, nameof(complexity));
        PacePercent = Guard.InRange(pacePercent, (int)AdaptationProfile.MinPacePercent, (int)AdaptationProfile.MaxPacePercent, nameof(pacePercent));
        RoundCount = Guard.InRange(roundCount, 1, 20, nameof(roundCount));
        RoundDuration = Guard.Positive(roundDuration, nameof(roundDuration));
        RestDuration = Guard.NotNegative(restDuration, nameof(restDuration));
        ExcludedTechniqueIds = ImmutableLists.Snapshot(excludedTechniqueIds ?? [], nameof(excludedTechniqueIds), requireNonEmpty: false)
            .Select(id => Guard.NotBlank(id, nameof(excludedTechniqueIds)).Trim())
            .Distinct(StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToImmutableArray();
    }

    /// <summary>Combat sport.</summary>
    public CombatSport Sport { get; }

    /// <summary>Ruleset key within the sport.</summary>
    public string RulesetId { get; }

    /// <summary>Training objective of the workout.</summary>
    public WorkoutObjective Objective { get; }

    /// <summary>Level the workout is aimed at.</summary>
    public SkillLevel SkillLevel { get; }

    /// <summary>Heavy bag or shadowboxing.</summary>
    public TrainingMode TrainingMode { get; }

    /// <summary>Overall intensity, 1 to 10.</summary>
    public int Intensity { get; }

    /// <summary>Demand of the combinations, 1 to 10.</summary>
    public int Complexity { get; }

    /// <summary>Command pace, percent of nominal.</summary>
    public int PacePercent { get; }

    /// <summary>Number of main rounds.</summary>
    public int RoundCount { get; }

    /// <summary>Length of one round.</summary>
    public TimeSpan RoundDuration { get; }

    /// <summary>Rest between rounds.</summary>
    public TimeSpan RestDuration { get; }

    /// <summary>Technique ids that must not be used, ordinal-sorted and distinct.</summary>
    public ImmutableArray<string> ExcludedTechniqueIds { get; }

    /// <inheritdoc />
    public bool Equals(WorkoutRecommendationSpec? other) =>
        other is not null
        && Sport == other.Sport && RulesetId == other.RulesetId && Objective == other.Objective && SkillLevel == other.SkillLevel
        && TrainingMode == other.TrainingMode && Intensity == other.Intensity && Complexity == other.Complexity && PacePercent == other.PacePercent
        && RoundCount == other.RoundCount && RoundDuration == other.RoundDuration && RestDuration == other.RestDuration
        && ImmutableLists.SequenceEqual(ExcludedTechniqueIds, other.ExcludedTechniqueIds);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Sport);
        hash.Add(RulesetId);
        hash.Add(Objective);
        hash.Add(SkillLevel);
        hash.Add(TrainingMode);
        hash.Add(Intensity);
        hash.Add(Complexity);
        hash.Add(PacePercent);
        hash.Add(RoundCount);
        hash.Add(RoundDuration);
        hash.Add(RestDuration);
        hash.Add(ImmutableLists.Hash(ExcludedTechniqueIds));
        return hash.ToHashCode();
    }
}
