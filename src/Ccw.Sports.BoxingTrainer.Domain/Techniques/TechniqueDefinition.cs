using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Techniques;

/// <summary>
/// Catalogue entry describing one announceable technique: its stable id (the key used by <see cref="TechniqueCall"/>),
/// stance-relative limb, target level, range, baseline selection weight, spoken-command key and the metadata the
/// sport rulesets and transition grammar need (minimum skill level, cadence, stance effect, repeatability, the sports
/// whose vocabulary contains it and, for defences, what they answer). Immutable and validated on construction.
/// Instances are catalogue singletons with reference equality; compare <see cref="Id"/> to identify a technique across
/// catalogues. Produced by <see cref="TechniqueCatalog"/>.
/// A technique that <see cref="IsAuthoredOnly"/> is left out of <see cref="TransitionMatrix"/>, so generated workouts never use it.
/// One that <see cref="IsLateRoundsOnly"/> is generated only in the last rounds of a workout, unless the user made it mandatory.
/// </summary>
public sealed class TechniqueDefinition
{
    /// <summary>Smallest allowed baseline weight.</summary>
    public const int MinBaselineWeight = 1;

    /// <summary>Largest allowed baseline weight.</summary>
    public const int MaxBaselineWeight = 100;

    /// <summary>Creates a validated definition.</summary>
    /// <param name="id">Stable technique key, unique within a catalogue.</param>
    /// <param name="category">Technique family.</param>
    /// <param name="limb">Stance-relative limb; <see cref="StanceLimb.None"/> for defences, footwork and conditioning.</param>
    /// <param name="targetLevel">Target height for strikes; <see cref="TargetLevel.None"/> for everything else.</param>
    /// <param name="range">Distance at which the technique is thrown.</param>
    /// <param name="baselineWeight">Relative selection frequency before drill-specific adjustments (1-100).</param>
    /// <param name="audioKey">Semantic key of the spoken command.</param>
    /// <param name="minimumSkill">Lowest skill level the technique is introduced at.</param>
    /// <param name="cadence">Recovery demand.</param>
    /// <param name="stanceEffect">Effect on the relative stance.</param>
    /// <param name="repeatable">Whether it may directly follow itself.</param>
    /// <param name="sports">Sports whose vocabulary contains the technique (non-empty).</param>
    /// <param name="defendsAgainst">Strike categories a defence answers; required for defences and forbidden otherwise.</param>
    /// <param name="defendsLevels">Target levels a defence answers; required for defences and forbidden otherwise.</param>
    /// <param name="isFrontKick">Whether this is a front kick that may open a combination.</param>
    /// <param name="isAuthoredOnly">Whether only hand-authored workouts use the technique.</param>
    /// <param name="isLateRoundsOnly">Whether generated workouts call the technique only towards their end.</param>
    public TechniqueDefinition(
        string id,
        TechniqueCategory category,
        StanceLimb limb,
        TargetLevel targetLevel,
        TechniqueRange range,
        int baselineWeight,
        string audioKey,
        SkillLevel minimumSkill,
        TechniqueCadence cadence,
        StanceEffect stanceEffect,
        bool repeatable,
        IEnumerable<CombatSport> sports,
        IEnumerable<TechniqueCategory>? defendsAgainst = null,
        IEnumerable<TargetLevel>? defendsLevels = null,
        bool isFrontKick = false,
        bool isAuthoredOnly = false,
        bool isLateRoundsOnly = false)
    {
        Id = Guard.NotBlank(id, nameof(id));
        Category = Guard.Defined(category, nameof(category));
        Limb = Guard.Defined(limb, nameof(limb));
        TargetLevel = Guard.Defined(targetLevel, nameof(targetLevel));
        Range = Guard.Defined(range, nameof(range));
        BaselineWeight = Guard.InRange(baselineWeight, MinBaselineWeight, MaxBaselineWeight, nameof(baselineWeight));
        AudioKey = Guard.NotBlank(audioKey, nameof(audioKey));
        MinimumSkill = Guard.Defined(minimumSkill, nameof(minimumSkill));
        Cadence = Guard.Defined(cadence, nameof(cadence));
        StanceEffect = Guard.Defined(stanceEffect, nameof(stanceEffect));
        Repeatable = repeatable;
        IsFrontKick = isFrontKick;
        IsAuthoredOnly = isAuthoredOnly;
        IsLateRoundsOnly = isLateRoundsOnly;

        if (sports is null)
        {
            throw new DomainValidationException("sports must not be null.");
        }

        Sports = sports.Distinct().OrderBy(s => s).ToImmutableArray();
        if (Sports.IsEmpty)
        {
            throw new DomainValidationException("sports must contain at least one sport.");
        }

        foreach (var sport in Sports)
        {
            Guard.Defined(sport, nameof(sports));
        }

        DefendsAgainst = (defendsAgainst ?? []).Distinct().OrderBy(c => c).ToImmutableArray();
        DefendsLevels = (defendsLevels ?? []).Distinct().OrderBy(l => l).ToImmutableArray();
        foreach (var covered in DefendsAgainst)
        {
            Guard.Defined(covered, nameof(defendsAgainst));
        }

        foreach (var level in DefendsLevels)
        {
            Guard.Defined(level, nameof(defendsLevels));
        }

        ValidateConsistency();
    }

    /// <summary>Stable technique key.</summary>
    public string Id { get; }

    /// <summary>Technique family.</summary>
    public TechniqueCategory Category { get; }

    /// <summary>Whether this technique is a long-range front kick that may open a combination.</summary>
    public bool IsFrontKick { get; }

    /// <summary>Whether only hand-authored workouts use the technique; the generator never picks it.</summary>
    public bool IsAuthoredOnly { get; }

    /// <summary>Whether generated workouts call the technique only towards their end.</summary>
    public bool IsLateRoundsOnly { get; }

    /// <summary>Stance-relative limb.</summary>
    public StanceLimb Limb { get; }

    /// <summary>Target height, or <see cref="TargetLevel.None"/> when not a strike.</summary>
    public TargetLevel TargetLevel { get; }

    /// <summary>Distance at which the technique is thrown.</summary>
    public TechniqueRange Range { get; }

    /// <summary>Relative selection frequency, 1-100.</summary>
    public int BaselineWeight { get; }

    /// <summary>Semantic key of the spoken command (e.g. <c>technique.jab</c>).</summary>
    public string AudioKey { get; }

    /// <summary>Lowest skill level the technique is introduced at.</summary>
    public SkillLevel MinimumSkill { get; }

    /// <summary>Recovery demand.</summary>
    public TechniqueCadence Cadence { get; }

    /// <summary>Effect on the relative stance.</summary>
    public StanceEffect StanceEffect { get; }

    /// <summary>Whether the technique may directly follow itself.</summary>
    public bool Repeatable { get; }

    /// <summary>Sports whose vocabulary contains the technique, ordered.</summary>
    public ImmutableArray<CombatSport> Sports { get; }

    /// <summary>For defences, the strike categories answered; otherwise empty.</summary>
    public ImmutableArray<TechniqueCategory> DefendsAgainst { get; }

    /// <summary>For defences, the target levels answered; otherwise empty.</summary>
    public ImmutableArray<TargetLevel> DefendsLevels { get; }

    /// <summary>Whether this is an offensive technique (punch, kick, knee or elbow).</summary>
    public bool IsStrike => Category is TechniqueCategory.Punch or TechniqueCategory.Kick or TechniqueCategory.Knee or TechniqueCategory.Elbow;

    /// <summary>Whether this technique uses a leg.</summary>
    public bool UsesLeg => Limb is StanceLimb.LeadLeg or StanceLimb.RearLeg;

    /// <summary>Whether this technique is a defence that answers the given incoming strike.</summary>
    public bool Answers(TechniqueDefinition incoming)
    {
        ArgumentNullException.ThrowIfNull(incoming);
        return Category == TechniqueCategory.Defense
            && incoming.IsStrike
            && DefendsAgainst.Contains(incoming.Category)
            && DefendsLevels.Contains(incoming.TargetLevel);
    }

    /// <summary>Creates the <see cref="TechniqueCall"/> that announces this technique in a drill.</summary>
    public TechniqueCall ToCall() => new(Id, Category, Limb, TargetLevel);

    /// <inheritdoc />
    public override string ToString() => Id;

    private void ValidateConsistency()
    {
        var isDefense = Category == TechniqueCategory.Defense;
        if (isDefense && (DefendsAgainst.IsEmpty || DefendsLevels.IsEmpty))
        {
            throw new DomainValidationException($"Defence '{Id}' must declare what it defends against and at which levels.");
        }

        if (!isDefense && (!DefendsAgainst.IsEmpty || !DefendsLevels.IsEmpty))
        {
            throw new DomainValidationException($"Technique '{Id}' is not a defence and must not declare defence coverage.");
        }

        ValidateFrontKickConsistency();

        if (isDefense && DefendsAgainst.Any(c => c is not (TechniqueCategory.Punch or TechniqueCategory.Kick or TechniqueCategory.Knee or TechniqueCategory.Elbow)))
        {
            throw new DomainValidationException($"Defence '{Id}' may only answer strike categories.");
        }

        if (isDefense && DefendsLevels.Contains(TargetLevel.None))
        {
            throw new DomainValidationException($"Defence '{Id}' must answer concrete target levels.");
        }

        if (IsStrike)
        {
            if (TargetLevel == TargetLevel.None)
            {
                throw new DomainValidationException($"Strike '{Id}' requires a target level.");
            }

            if (Limb == StanceLimb.None)
            {
                throw new DomainValidationException($"Strike '{Id}' requires a limb.");
            }

            if (Cadence == TechniqueCadence.Committed && Repeatable)
            {
                throw new DomainValidationException($"Committed strike '{Id}' cannot be repeatable: the same-limb recovery rule always rejects it.");
            }

            var legStrike = Category is TechniqueCategory.Kick or TechniqueCategory.Knee;
            if (legStrike != UsesLeg)
            {
                throw new DomainValidationException($"Strike '{Id}' uses a limb that does not match its category.");
            }
        }
        else if (TargetLevel != TargetLevel.None)
        {
            throw new DomainValidationException($"Non-strike '{Id}' must not have a target level.");
        }

        if (!IsStrike && Limb != StanceLimb.None)
        {
            throw new DomainValidationException($"Technique '{Id}' must not name a limb.");
        }

        if (StanceEffect != StanceEffect.None && Category is not (TechniqueCategory.Footwork or TechniqueCategory.Kick))
        {
            throw new DomainValidationException($"Technique '{Id}' cannot alter the stance.");
        }
    }

    private void ValidateFrontKickConsistency()
    {
        if (IsFrontKick && (Category != TechniqueCategory.Kick || !UsesLeg || Range != TechniqueRange.Long))
        {
            throw new DomainValidationException($"Front-kick technique '{Id}' must be a long-range leg kick.");
        }
    }
}
