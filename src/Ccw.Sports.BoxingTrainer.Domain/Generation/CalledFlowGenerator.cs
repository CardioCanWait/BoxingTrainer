using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// Generates the flow of combinations a coach calls one after another. Each combination is repeated for several calls before one move is added to extend it;
/// when it reaches the requested length or cannot be extended legally, a new two-move combination starts. Every call uses valid transitions, has at least two
/// strikes and never repeats a move three times in a row. Free-form calls repeat a move at most twice; validated source-family stages may use their authored non-consecutive repeats. Source families may start at three moves or skip a defense-ending stage to add its counter, and only validated source-backed counter sequences may contain two defences. Every call holds
/// at most two kicks or knees, keeps pivot as supported in-combination footwork and limits committed moves in a row. A fresh combination avoids
/// the recent call history when possible. Most starts use validated owner-supplied families; a smaller share remains weighted free-form generation, so
/// emphasis can surface other callable techniques. Techniques kept for the end of a workout appear only when
/// <see cref="GenerationOptions.LateRound"/> is set. Selection favours the baseline weights scaled by the user's emphasis,
/// alternating sides and opening with the jab. Excluded techniques never appear. One instance serves one round; <see cref="CalledRoundGenerator"/> owns it.
/// The output depends only on the options, the random stream and the calls made before.
/// </summary>
public sealed class CalledFlowGenerator
{
    private const int Attempts = 400;
    private const int RecentCalls = 6;
    private const int FreeFormStartDenominator = 5;

    private static readonly string[] Defences = ["slip", "duck", "roll", "parry", "check-kick", "evade-low-kick"];

    /// <summary>A source-backed sequence and the cue lengths at which its trainee practices each stage.</summary>
    private sealed record ProgressionFamily(string[] Techniques, int[] StageLengths);

    /// <summary>The stages of a progression family after validation for this generator's ruleset and skill.</summary>
    private sealed record ProgressionStages(
        ProgressionFamily Source,
        ImmutableArray<ImmutableArray<TechniqueDefinition>> Stages,
        int ActiveStageCount);

    // These supported owner-supplied progressions are filtered through sport, skill, exclusions and transition rules before selection.
    private static readonly ProgressionFamily[] ProgressionFamilies =
    [
        Family("jab", "cross", "lead-body-hook", "rear-low-kick", "cross", "jab"),
        Family("jab", "jab", "lead-hook", "rear-low-kick", "cross", "lead-uppercut"),
        Family("jab", "cross", "rear-middle-kick", "cross", "lead-hook", "rear-knee"),
        Family("jab", "cross", "lead-hook", "rear-low-kick", "cross", "lead-uppercut", "rear-high-kick"),
        Family("jab", "switch-kick", "cross", "lead-hook", "rear-middle-kick"),
        Family("jab", "cross", "rear-low-kick", "cross", "lead-hook", "lead-uppercut", "rear-high-kick"),
        Family("jab", "lead-body-hook", "rear-uppercut", "lead-hook", "rear-low-kick", "rear-high-kick"),
        StagedFamily([2, 3, 5, 6], "jab", "cross", "lead-hook", "slip", "lead-body-hook", "rear-low-kick"),
        Family("jab", "cross", "lead-hook", "rear-low-kick", "lead-knee"),
        Family("jab", "cross", "lead-elbow", "rear-elbow", "rear-knee"),
        Family("jab", "lead-hook", "lead-elbow", "rear-elbow", "lead-knee"),
        Family("jab", "cross", "rear-middle-kick", "lead-knee", "rear-elbow"),
        Family("cross", "lead-hook", "lead-elbow", "rear-knee", "rear-elbow", "lead-knee"),
        Family("jab", "body-cross", "lead-elbow", "rear-elbow", "lead-knee", "rear-knee"),
        Family("jab", "cross", "lead-uppercut", "rear-elbow", "lead-hook", "rear-low-kick"),
        Family("jab", "cross", "lead-hook", "rear-uppercut", "cross"),
        Family("lead-teep", "jab", "cross", "rear-low-kick"),
        Family("jab", "cross", "lead-hook", "lead-body-hook", "cross"),
        StagedFamily([3, 4, 6], "slip", "cross", "lead-hook", "cross", "roll", "lead-hook"),
        Family("jab", "body-cross", "lead-hook", "rear-uppercut", "lead-hook", "cross"),
        Family("jab", "jab", "body-cross", "lead-hook", "rear-hook", "lead-uppercut"),
        Family("jab", "cross", "lead-hook", "pivot", "cross", "lead-hook", "cross"),
        Family("jab", "lead-hook", "lead-body-hook", "cross", "lead-uppercut", "cross"),
        Family("jab", "cross", "lead-hook", "cross", "lead-uppercut", "cross", "lead-hook"),
        Family("jab", "cross", "lead-hook", "rear-back-fist"),
        Family("jab", "cross", "rear-low-kick", "lead-back-fist"),
        Family("jab", "cross", "lead-hook", "rear-back-kick"),
        Family("jab", "cross", "lead-back-kick"),
    ];

    private static ProgressionFamily Family(params string[] techniques) =>
        new(techniques, [.. Enumerable.Range(2, techniques.Length - 1)]);

    private static ProgressionFamily StagedFamily(int[] stageLengths, params string[] techniques) =>
        new(techniques, stageLengths);

    private readonly GenerationOptions _options;
    private readonly bool _firstRound;
    private readonly bool _hasUsableHandOpener;
    private readonly ImmutableArray<TechniqueDefinition> _pool;
    private readonly ImmutableArray<ProgressionStages> _eligibleProgressionFamilies;
    private readonly List<ImmutableArray<TechniqueDefinition>> _history = [];
    private ImmutableArray<TechniqueDefinition> _current = [];
    private ProgressionStages? _currentFamily;
    private int _currentStageIndex;
    private int _stageCallsRemaining;

    /// <summary>Creates the flow of one round for the given options, applying first-round hand-opening rules when requested.</summary>
    /// <param name="options">Generation configuration and legal technique matrix.</param>
    /// <param name="firstRound">Whether this is the introductory round, whose combinations open with a hand strike.</param>
    public CalledFlowGenerator(GenerationOptions options, bool firstRound = false)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _firstRound = firstRound;
        _pool = [.. options.Matrix.Techniques.Where(IsCallable)];
        _hasUsableHandOpener = _pool.Any(technique => technique.Category == TechniqueCategory.Punch && technique.Range != TechniqueRange.Close);
        _eligibleProgressionFamilies = [.. ProgressionFamilies.Select(ValidateFamily).Where(family => family is not null).Select(family => family!)];
    }

    /// <summary>Whether the current progressive stage still has calls to repeat before it can grow.</summary>
    public bool HasPendingStageRepeat => _stageCallsRemaining > 0 && !_current.IsEmpty;

    /// <summary>The current combination when it still has scheduled repetitions, otherwise an empty combination.</summary>
    public ImmutableArray<TechniqueDefinition> PendingStageRepeat => HasPendingStageRepeat ? _current : [];

    /// <summary>The next combination, of two to <paramref name="maxLength"/> moves.</summary>
    /// <exception cref="DomainValidationException">The available techniques allow no combination at all.</exception>
    public ImmutableArray<TechniqueDefinition> Next(GenerationRandom random, int maxLength)
    {
        ArgumentNullException.ThrowIfNull(random);
        Guard.InRange(maxLength, 2, int.MaxValue, nameof(maxLength));
        ImmutableArray<TechniqueDefinition>? fallback = null;
        ProgressionStages? fallbackFamily = null;
        var fallbackStage = 0;
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            if (_stageCallsRemaining > 0)
            {
                _stageCallsRemaining--;
                return Record(_current);
            }

            var extending = !_current.IsEmpty && _current.Length < maxLength;
            var family = extending ? _currentFamily : null;
            var stage = _currentStageIndex + 1;
            var candidate = extending ? Extend(random, maxLength) : null;

            if (!extending)
            {
                (family, candidate) = SelectStart(random, maxLength);
                stage = 0;
            }

            // If no legal extension exists, start a new combination instead.
            if (extending && candidate is null)
            {
                extending = false;
                (family, candidate) = SelectStart(random, maxLength);
                stage = 0;
            }

            if (candidate is not { } combination || !IsSound(combination, maxLength, authoredStage: family is not null))
            {
                continue;
            }

            fallback = combination;
            fallbackFamily = family;
            fallbackStage = stage;
            if (extending || !_history.TakeLast(RecentCalls).Any(h => h.SequenceEqual(combination)))
            {
                return StartStage(combination, random, family, stage);
            }
        }

        return StartStage(fallback ?? throw new DomainValidationException($"The available techniques allow no combination under {_options.Matrix.Ruleset} at {_options.Skill}."), random, fallbackFamily, fallbackStage);
    }

    /// <summary>A combination that contains <paramref name="required"/>, used to place the techniques the athlete asked for.</summary>
    /// <exception cref="DomainValidationException">No sound combination can hold the technique.</exception>
    public ImmutableArray<TechniqueDefinition> NextWith(GenerationRandom random, int maxLength, TechniqueDefinition required)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(required);
        return TryNextWith(random, maxLength, required)
            ?? throw new DomainValidationException($"No combination can hold the mandatory technique '{required.Id}'.");
    }

    /// <summary>A new combination that contains <paramref name="required"/>, or null when none can be built around it.</summary>
    public ImmutableArray<TechniqueDefinition>? TryNextWith(GenerationRandom random, int maxLength, TechniqueDefinition required)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(required);
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            if (Seed(random, 2 + random.NextInt(Math.Min(2, maxLength - 1))) is not { } seed)
            {
                continue;
            }

            var combination = seed.SetItem(random.NextInt(seed.Length), required);
            if (IsSound(combination, maxLength))
            {
                return StartStage(combination, random, null, 0);
            }
        }

        return null;
    }

    private ImmutableArray<TechniqueDefinition> StartStage(ImmutableArray<TechniqueDefinition> combination, GenerationRandom random, ProgressionStages? family, int stageIndex)
    {
        _stageCallsRemaining = RepetitionsForStage(combination.Length, random) - 1;
        _current = combination;
        _currentFamily = family;
        _currentStageIndex = stageIndex;
        return Record(combination);
    }

    private static int RepetitionsForStage(int length, GenerationRandom random) => length switch
        {
            <= 2 => 2,
            <= 4 => 3 + random.NextInt(3),
            _ => 2 + random.NextInt(2),
        };

    private ImmutableArray<TechniqueDefinition> Record(ImmutableArray<TechniqueDefinition> combination)
    {
        _history.Add(combination);
        return combination;
    }

    private bool IsCallable(TechniqueDefinition technique) =>
        _options.Emphasis.IsAllowed(technique.Id)
        && (_options.LateRound || !technique.IsLateRoundsOnly || _options.Emphasis.Get(technique.Id) == TechniqueEmphasis.Mandatory)
        && technique.Category is not (TechniqueCategory.Conditioning or TechniqueCategory.WarmUp or TechniqueCategory.CoolDown)
        && technique.StanceEffect != StanceEffect.Changes
        && (technique.IsStrike || Defences.Contains(technique.Id) || technique.Id is "pivot"
            || _options.Emphasis.Get(technique.Id) == TechniqueEmphasis.Mandatory);

    private ImmutableArray<TechniqueDefinition>? Seed(GenerationRandom random, int length)
    {
        var moves = ImmutableArray.CreateBuilder<TechniqueDefinition>(length);
        while (moves.Count < length)
        {
            if (Pick(random, moves.Count == 0 ? null : moves[^1], null) is not { } move)
            {
                return null;
            }

            moves.Add(move);
        }

        return moves.ToImmutable();
    }

    private TechniqueDefinition? Pick(GenerationRandom random, TechniqueDefinition? previous, TechniqueDefinition? following)
    {
        var candidates = _pool.Where(t => (previous is not null || IsAllowedOpener(t))
            && (previous is null || _options.Matrix.IsValid(previous.Id, t.Id))
            && (following is null || _options.Matrix.IsValid(t.Id, following.Id))).ToList();
        return WeightedPicker.TryPick(random, candidates, t => Weight(t, previous, following), out var picked) ? picked : null;
    }

    private ImmutableArray<TechniqueDefinition>? Extend(GenerationRandom random, int maxLength)
    {
        if (_currentFamily is { } family)
        {
            var nextStage = _currentStageIndex + 1;
            return nextStage < family.ActiveStageCount ? family.Stages[nextStage] : null;
        }

        var previous = _current[^1];
        var candidates = _pool.Where(t => _options.Matrix.IsValid(previous.Id, t.Id) && IsSound(_current.Add(t), maxLength)).ToList();
        return WeightedPicker.TryPick(random, candidates, t => Weight(t, previous, null), out var picked) ? _current.Add(picked) : null;
    }

    private ProgressionStages? SelectFamily(GenerationRandom random, int maxLength)
    {
        var candidates = _eligibleProgressionFamilies
            .Select(family => family with { ActiveStageCount = family.Stages.TakeWhile(stage => stage.Length <= maxLength).Count() })
            .Where(family => family.ActiveStageCount > 0)
            .ToList();

        return WeightedPicker.TryPick(random, candidates, FamilyWeight, out var selected) ? selected : null;
    }

    private (ProgressionStages? Family, ImmutableArray<TechniqueDefinition>? Combination) SelectStart(GenerationRandom random, int maxLength)
    {
        var family = SelectFamily(random, maxLength);
        if (family is null || random.NextInt(FreeFormStartDenominator) == 0)
        {
            return (null, Seed(random, 2));
        }

        return (family, family.Stages[0]);
    }

    private int FamilyWeight(ProgressionStages family)
    {
        var weight = 0;
        var finalStage = family.Stages[family.ActiveStageCount - 1];
        for (var index = 0; index < finalStage.Length; index++)
        {
            weight += Weight(finalStage[index], index == 0 ? null : finalStage[index - 1], null);
        }

        return Math.Max(1, weight);
    }

    private int Weight(TechniqueDefinition technique, TechniqueDefinition? previous, TechniqueDefinition? following)
    {
        var weight = _options.Emphasis.WeightPercent(technique);
        weight *= (_options.Objective, technique.Cadence) switch
        {
            (WorkoutObjective.SpeedAndPower, TechniqueCadence.Committed) => 2,
            (WorkoutObjective.SpeedAndPower, TechniqueCadence.Quick) => 2,
            _ => 1,
        };
        if (technique.Category == TechniqueCategory.Footwork || (technique.Category == TechniqueCategory.Defense && _options.Skill != SkillLevel.Beginner))
        {
            weight /= 3;
        }

        // Combinations should usually open from range: with the jab, or else the cross.
        if (previous is null && technique.Category == TechniqueCategory.Punch)
        {
            var (jabMultiplier, crossMultiplier) = _firstRound ? (8, 4) : (4, 1);
            weight = technique.Id switch { "jab" => weight * jabMultiplier, "cross" => weight * crossMultiplier, _ => weight / 3 };
        }

        foreach (var neighbour in new[] { previous, following })
        {
            if (neighbour is null || Side(neighbour) == 0 || Side(technique) == 0)
            {
                continue;
            }

            // Natural combinations alternate sides; the double jab is the common exception.
            weight = Side(neighbour) != Side(technique) ? weight * 4 : technique.Id == "jab" && neighbour.Id == "jab" ? weight : weight / 4;
        }

        return Math.Max(1, weight);
    }

    private static int Side(TechniqueDefinition technique) => technique.Limb switch
    {
        StanceLimb.LeadHand or StanceLimb.LeadLeg => 1,
        StanceLimb.RearHand or StanceLimb.RearLeg => 2,
        _ => 0,
    };

    private ProgressionStages? ValidateFamily(ProgressionFamily family)
    {
        if (family.StageLengths.Length == 0 || family.StageLengths[^1] != family.Techniques.Length
            || family.Techniques.Any(id => !_pool.Any(technique => technique.Id == id)))
        {
            return null;
        }

        var definitions = family.Techniques.Select(_options.Matrix.Get).ToArray();
        var stages = family.StageLengths.Select(length => definitions.Take(length).ToImmutableArray()).ToImmutableArray();
        return stages.All(stage => IsSound(stage, definitions.Length, authoredStage: true))
            ? new ProgressionStages(family, stages, stages.Length)
            : null;
    }

    private bool IsSound(ImmutableArray<TechniqueDefinition> combination, int maxLength, bool authoredStage = false)
    {
        if (combination.Length < 2 || combination.Length > maxLength)
        {
            return false;
        }

        return HasValidMoves(combination, authoredStage)
            && HasRealisticFrontKickPlacement(combination)
            && HasValidOpener(combination)
            && combination.Count(t => t.IsStrike) >= 2
            && (authoredStage || combination.GroupBy(t => t.Id).All(g => g.Count() <= 2))
            && (authoredStage || combination.Count(t => t.Category == TechniqueCategory.Defense) <= 1)
            && combination.Count(t => t.Category is TechniqueCategory.Kick or TechniqueCategory.Knee) <= 2;
    }

    /// <summary>Allows a teep to open a combination, but prevents it from following hand strikes that have closed distance.</summary>
    private static bool HasRealisticFrontKickPlacement(ImmutableArray<TechniqueDefinition> combination)
    {
        for (var index = 0; index < combination.Length; index++)
        {
            if (combination[index].IsFrontKick
                && combination.Take(index).Any(technique => technique.Category is TechniqueCategory.Punch or TechniqueCategory.Elbow or TechniqueCategory.Knee))
            {
                return false;
            }
        }

        return true;
    }

    private bool HasValidMoves(ImmutableArray<TechniqueDefinition> combination, bool authoredStage)
    {
        var committedRun = 0;
        // An authored progression stage keeps its own committed run, repeats and defences; only free-form combinations are capped.
        var committedCap = authoredStage ? combination.Length : _options.Skill switch { SkillLevel.Beginner => 2, SkillLevel.Intermediate => 2, _ => 3 };

        for (var index = 0; index < combination.Length; index++)
        {
            var move = combination[index];
            committedRun = move.Cadence == TechniqueCadence.Committed ? committedRun + 1 : 0;
            if (committedRun > committedCap
                || !IsTransitionValid(combination, index)
                || IsInvalidEndingOrFootwork(combination, index))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsTransitionValid(ImmutableArray<TechniqueDefinition> combination, int index) =>
        (index == 0 || _options.Matrix.IsValid(combination[index - 1].Id, combination[index].Id))
        && (index < 2 || combination[index - 1].Id != combination[index].Id || combination[index - 2].Id != combination[index].Id);

    private bool IsInvalidEndingOrFootwork(ImmutableArray<TechniqueDefinition> combination, int index)
    {
        var move = combination[index];
        var last = index == combination.Length - 1;
        return last && (move.Category == TechniqueCategory.Defense || !IsValidFinalMove(move))
            || !last && move.Category == TechniqueCategory.Footwork && move.Id != "pivot";
    }

    private bool HasValidOpener(ImmutableArray<TechniqueDefinition> combination)
    {
        var opener = combination[0];
        return IsAllowedOpener(opener);
    }

    private bool IsAllowedOpener(TechniqueDefinition technique)
    {
        return technique.Range != TechniqueRange.Close
            && !(_firstRound && technique.Category == TechniqueCategory.Kick && technique.TargetLevel == TargetLevel.High)
            && (!_firstRound || !_hasUsableHandOpener || technique.Category == TechniqueCategory.Punch);
    }

    private bool IsValidFinalMove(TechniqueDefinition move) => _options.Objective != WorkoutObjective.SpeedAndPower
        || (move.Cadence == TechniqueCadence.Committed && move.Id != "jab"
            && !(move.Category == TechniqueCategory.Kick && move.TargetLevel == TargetLevel.High));
}
