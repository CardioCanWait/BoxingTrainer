using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Planning;

/// <summary>
/// Everything needed to plan one workout: sport and ruleset, skill, training mode, intensity, the round structure (count, length, strategy, optional per-round
/// objectives), whether to add a warm-up and cooldown, technique emphasis and the duration caps to respect. Immutable and validated on construction; the
/// same request always plans the same workout because all randomness derives from <see cref="Seed"/>. Consumed by <c>WorkoutPlanner</c>.
/// </summary>
public sealed record WorkoutPlanRequest
{
    /// <summary>Creates a request; see the property documentation for the accepted ranges.</summary>
    public WorkoutPlanRequest(
        CombatSport sport,
        SkillLevel skill,
        WorkoutObjective objective,
        ProgressionStrategy strategy,
        int roundCount,
        TimeSpan roundDuration,
        int intensity,
        int seed,
        string? rulesetId = null,
        TrainingMode trainingMode = TrainingMode.HeavyBag,
        bool includeWarmUp = true,
        bool includeCoolDown = true,
        EmphasisProfile? emphasis = null,
        bool allowConditioning = true,
        IEnumerable<WorkoutObjective>? roundObjectives = null,
        WorkoutDurationCaps? caps = null,
        IEnumerable<TechniqueCategory>? coveredCategories = null,
        int comboLengthStep = 0)
    {
        Sport = Guard.Defined(sport, nameof(sport));
        Skill = Guard.Defined(skill, nameof(skill));
        Objective = Guard.Defined(objective, nameof(objective));
        Strategy = Guard.Defined(strategy, nameof(strategy));
        Caps = caps ?? WorkoutDurationCaps.Default;
        RoundCount = Guard.InRange(roundCount, 1, Caps.MaxRounds, nameof(roundCount));
        RoundDuration = Guard.Positive(roundDuration, nameof(roundDuration));
        if (RoundDuration < Caps.MinRound || RoundDuration > Caps.MaxRound)
        {
            throw new DomainValidationException($"roundDuration must be between {Caps.MinRound} and {Caps.MaxRound} but was {RoundDuration}.");
        }

        Intensity = Guard.InRange(intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty, nameof(intensity));
        Seed = seed;
        RulesetId = rulesetId is null ? null : Guard.NotBlank(rulesetId, nameof(rulesetId));
        TrainingMode = Guard.Defined(trainingMode, nameof(trainingMode));
        IncludeWarmUp = includeWarmUp;
        IncludeCoolDown = includeCoolDown;
        Emphasis = emphasis ?? EmphasisProfile.Default;
        AllowConditioning = allowConditioning;
        ComboLengthStep = Guard.InRange(comboLengthStep, GenerationOptions.MinComboLengthStep, GenerationOptions.MaxComboLengthStep, nameof(comboLengthStep));

        var perRound = (roundObjectives ?? []).ToImmutableArray();
        foreach (var each in perRound)
        {
            Guard.Defined(each, nameof(roundObjectives));
        }

        if (!perRound.IsEmpty)
        {
            if (Strategy != ProgressionStrategy.IndependentFocusRounds)
            {
                throw new DomainValidationException("roundObjectives are only valid for independent focus rounds.");
            }

            if (perRound.Length != RoundCount)
            {
                throw new DomainValidationException($"roundObjectives must list one objective per round ({RoundCount}) but had {perRound.Length}.");
            }
        }

        RoundObjectives = perRound;
        CoveredCategories = [.. (coveredCategories ?? []).Select(category => Guard.Defined(category, nameof(coveredCategories))).Distinct().Order()];
    }

    /// <summary>Sport the workout is for.</summary>
    public CombatSport Sport { get; }

    /// <summary>Ruleset id for <see cref="Sport"/> (for example <c>k-1</c>); <see langword="null"/> selects the sport's default ruleset.</summary>
    public string? RulesetId { get; }

    /// <summary>Practitioner skill level; limits the techniques and combination length.</summary>
    public SkillLevel Skill { get; }

    /// <summary>Overall objective; with independent rounds and no <see cref="RoundObjectives"/> it is the base for the rotating round focus.</summary>
    public WorkoutObjective Objective { get; }

    /// <summary>How the rounds relate to each other.</summary>
    public ProgressionStrategy Strategy { get; }

    /// <summary>Number of training rounds (warm-up and cooldown excluded), 1 up to <see cref="WorkoutDurationCaps.MaxRounds"/>.</summary>
    public int RoundCount { get; }

    /// <summary>Length of every training round, within the caps.</summary>
    public TimeSpan RoundDuration { get; }

    /// <summary>Overall intensity from 1 to 10.</summary>
    public int Intensity { get; }

    /// <summary>Seed for all random choices.</summary>
    public int Seed { get; }

    /// <summary>Heavy bag or shadowboxing.</summary>
    public TrainingMode TrainingMode { get; }

    /// <summary>Whether an easy warm-up block is added before the first round.</summary>
    public bool IncludeWarmUp { get; }

    /// <summary>Whether a reduced-pace cooldown block is added after the last round.</summary>
    public bool IncludeCoolDown { get; }

    /// <summary>User technique emphasis (mandatory, reduced, excluded).</summary>
    public EmphasisProfile Emphasis { get; }

    /// <summary>Whether conditioning exercises (sprawls, burpees, ...) may appear.</summary>
    public bool AllowConditioning { get; }

    /// <summary>Optional explicit objective per round for independent rounds; empty when the planner picks the focus.</summary>
    public ImmutableArray<WorkoutObjective> RoundObjectives { get; }

    /// <summary>Duration limits the planned workout must respect.</summary>
    public WorkoutDurationCaps Caps { get; }

    /// <summary>
    /// Technique families the workout should call at least once each, as far as the ruleset, the level, the excluded techniques and the length of the rounds allow.
    /// </summary>
    public ImmutableArray<TechniqueCategory> CoveredCategories { get; }

    /// <summary>Punches added to (or taken from) the longest called combination the skill level allows.</summary>
    public int ComboLengthStep { get; private init; }

    /// <summary>The same request with another combination length step.</summary>
    public WorkoutPlanRequest WithComboLengthStep(int step) =>
        this with { ComboLengthStep = Guard.InRange(step, GenerationOptions.MinComboLengthStep, GenerationOptions.MaxComboLengthStep, nameof(step)) };
}
