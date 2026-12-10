using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// Generates the flow of combinations a coach calls one after another. Each combination is repeated for several calls before one move is added to extend it;
/// when it reaches the requested length or cannot be extended legally, a new two-move combination starts. Every call uses valid transitions, has at least two
/// strikes, never repeats a move three times in a row or more than twice, holds
/// at most two kicks or knees and one defence (never at the end), keeps pivot and step-back moves as supported in-combination footwork and limits committed moves in a row. A fresh combination avoids
/// the recent call history when possible. Selection favours the baseline weights scaled by the user's emphasis,
/// alternating sides and opening with the jab. Excluded techniques never appear. One instance serves one round; <see cref="CalledRoundGenerator"/> owns it.
/// The output depends only on the options, the random stream and the calls made before.
/// </summary>
public sealed class CalledFlowGenerator
{
    private const int Attempts = 400;
    private const int RecentCalls = 6;

    private static readonly string[] Defences = ["slip", "duck", "roll", "parry", "check-kick", "evade-low-kick"];
    private const string Retreat = "step-back";

    // Source-backed ladders use only techniques represented in the app. Each one is filtered again through the selected ruleset, skill, exclusions and transition matrix.
    private static readonly string[][] ProgressionFamilies =
    [
        ["jab", "jab", "cross", "lead-body-hook", "rear-low-kick", "cross", "jab"],
        ["jab", "cross", "lead-body-hook", "rear-low-kick", "cross", "jab"],
        ["jab", "jab", "lead-hook", "rear-low-kick", "cross", "rear-uppercut"],
        ["jab", "cross", "rear-middle-kick", "cross", "lead-hook", "rear-knee"],
        ["jab", "cross", "lead-hook", "rear-low-kick", "cross", "lead-uppercut", "rear-high-kick"],
        ["jab", "switch-kick", "cross", "lead-hook", "rear-middle-kick"],
        ["jab", "cross", "rear-low-kick", "cross", "lead-hook", "lead-uppercut", "rear-high-kick"],
        ["jab", "lead-body-hook", "rear-uppercut", "lead-hook", "rear-low-kick", "rear-high-kick"],
        ["lead-uppercut", "body-cross", "lead-hook", "lead-body-hook", "rear-high-kick"],
        ["jab", "cross", "lead-hook", "slip", "lead-body-hook", "rear-low-kick"],
        ["jab", "cross", "lead-teep", "cross", "rear-low-kick"],
        ["jab", "cross", "lead-teep", "cross", "rear-low-kick"],
        ["jab", "cross", "lead-hook", "rear-low-kick", "lead-knee"],
        ["jab", "cross", "lead-elbow", "rear-elbow", "rear-knee"],
        ["jab", "lead-hook", "lead-elbow", "rear-elbow", "lead-knee"],
        ["jab", "cross", "rear-middle-kick", "lead-knee", "rear-elbow"],
        ["cross", "lead-hook", "lead-elbow", "rear-knee", "rear-elbow", "lead-knee"],
        ["jab", "body-cross", "lead-elbow", "rear-elbow", "lead-knee", "rear-knee"],
        ["jab", "cross", "lead-uppercut", "rear-elbow", "lead-hook", "rear-low-kick"],
        ["jab", "cross", "lead-hook", "rear-low-kick", "lead-elbow", "rear-knee", "switch-kick"],
        ["jab", "cross", "lead-hook", "rear-uppercut", "cross"],
        ["jab", "cross", "lead-hook", "lead-body-hook", "cross"],
        ["slip", "cross", "lead-hook", "cross", "roll", "lead-hook"],
        ["jab", "body-cross", "lead-hook", "rear-uppercut", "lead-hook", "cross"],
        ["jab", "jab", "body-cross", "lead-hook", "rear-hook", "lead-uppercut"],
        ["lead-uppercut", "cross", "lead-hook", "lead-body-hook", "rear-uppercut", "lead-hook"],
        ["jab", "cross", "lead-hook", "pivot", "cross", "lead-hook", "cross"],
        ["jab", "cross", "step-back", "cross", "lead-hook", "body-cross", "lead-hook"],
        ["jab", "lead-hook", "lead-body-hook", "cross", "lead-uppercut", "cross"],
        ["jab", "cross", "lead-hook", "cross", "lead-uppercut", "cross", "lead-hook"],
    ];

    private readonly GenerationOptions _options;
    private readonly ImmutableArray<TechniqueDefinition> _pool;
    private readonly List<ImmutableArray<TechniqueDefinition>> _history = [];
    private ImmutableArray<TechniqueDefinition> _current = [];
    private ImmutableArray<TechniqueDefinition> _currentFamily = [];
    private int _stageCallsRemaining;

    /// <summary>Creates the flow of one round for the given options.</summary>
    public CalledFlowGenerator(GenerationOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _pool = [.. options.Matrix.Techniques.Where(IsCallable)];
    }

    /// <summary>The next combination, of two to <paramref name="maxLength"/> moves.</summary>
    /// <exception cref="DomainValidationException">The available techniques allow no combination at all.</exception>
    public ImmutableArray<TechniqueDefinition> Next(GenerationRandom random, int maxLength)
    {
        ArgumentNullException.ThrowIfNull(random);
        Guard.InRange(maxLength, 2, int.MaxValue, nameof(maxLength));
        ImmutableArray<TechniqueDefinition>? fallback = null;
        ImmutableArray<TechniqueDefinition>? fallbackFamily = null;
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            if (_stageCallsRemaining > 0)
            {
                _stageCallsRemaining--;
                return Record(_current);
            }

            var extending = !_current.IsEmpty && _current.Length < maxLength;
            ImmutableArray<TechniqueDefinition>? family = extending ? _currentFamily : null;
            var candidate = extending ? Extend(random, maxLength) : null;

            if (!extending)
            {
                family = SelectFamily(random, maxLength);
                candidate = family is { } selected ? [.. selected.Take(2)] : Seed(random, 2);
            }

            // If no legal extension exists, start a new combination instead.
            if (extending && candidate is null)
            {
                extending = false;
                family = SelectFamily(random, maxLength);
                candidate = family is { } selected ? [.. selected.Take(2)] : Seed(random, 2);
            }

            if (candidate is not { } combination || !IsSound(combination, maxLength))
            {
                continue;
            }

            fallback = combination;
            fallbackFamily = family;
            if (extending || !_history.TakeLast(RecentCalls).Any(h => h.SequenceEqual(combination)))
            {
                return StartStage(combination, random, family);
            }
        }

        return StartStage(fallback ?? throw new DomainValidationException($"The available techniques allow no combination under {_options.Matrix.Ruleset} at {_options.Skill}."), random, fallbackFamily);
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
            if (Seed(random, 2 + random.NextInt(Math.Min(3, maxLength - 1))) is not { } seed)
            {
                continue;
            }

            var combination = seed.SetItem(random.NextInt(seed.Length), required);
            if (IsSound(combination, maxLength))
            {
                return StartStage(combination, random, null);
            }
        }

        return null;
    }

    private ImmutableArray<TechniqueDefinition> StartStage(ImmutableArray<TechniqueDefinition> combination, GenerationRandom random, ImmutableArray<TechniqueDefinition>? family)
    {
        _stageCallsRemaining = RepetitionsForStage(combination.Length, random) - 1;
        _current = combination;
        _currentFamily = family ?? [];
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
        && technique.Category is not (TechniqueCategory.Conditioning or TechniqueCategory.WarmUp or TechniqueCategory.CoolDown)
        && technique.StanceEffect != StanceEffect.Changes
        && (technique.IsStrike || Defences.Contains(technique.Id) || technique.Id is Retreat or "pivot"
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
        var candidates = _pool.Where(t => (previous is null || _options.Matrix.IsValid(previous.Id, t.Id))
            && (following is null || _options.Matrix.IsValid(t.Id, following.Id))).ToList();
        return WeightedPicker.TryPick(random, candidates, t => Weight(t, previous, following), out var picked) ? picked : null;
    }

    private ImmutableArray<TechniqueDefinition>? Extend(GenerationRandom random, int maxLength)
    {
        var previous = _current[^1];
        if (!_currentFamily.IsEmpty)
        {
            if (_current.Length >= _currentFamily.Length)
            {
                return null;
            }

            var next = _currentFamily[..(_current.Length + 1)];
            return IsSound(next, maxLength) ? next : null;
        }

        var candidates = _pool.Where(t => _options.Matrix.IsValid(previous.Id, t.Id) && IsSound(_current.Add(t), maxLength)).ToList();
        return WeightedPicker.TryPick(random, candidates, t => Weight(t, previous, null), out var picked) ? _current.Add(picked) : null;
    }

    private ImmutableArray<TechniqueDefinition>? SelectFamily(GenerationRandom random, int maxLength)
    {
        var available = _pool.ToDictionary(technique => technique.Id, StringComparer.Ordinal);
        var candidates = new List<ImmutableArray<TechniqueDefinition>>();
        foreach (var source in ProgressionFamilies)
        {
            var length = Math.Min(source.Length, maxLength);
            if (length < 2 || source.Take(length).Any(id => !available.ContainsKey(id)))
            {
                continue;
            }

            var family = source.Take(length).Select(id => available[id]).ToImmutableArray();
            if (Enumerable.Range(2, family.Length - 1).All(stageLength => IsSound(family[..stageLength], maxLength)))
            {
                candidates.Add(family);
            }
        }

        return WeightedPicker.TryPick(random, candidates, FamilyWeight, out var selected) ? selected : null;
    }

    private int FamilyWeight(ImmutableArray<TechniqueDefinition> family)
    {
        var weight = 0;
        for (var index = 0; index < family.Length; index++)
        {
            weight += Weight(family[index], index == 0 ? null : family[index - 1], null);
        }

        return Math.Max(1, weight);
    }

    private int Weight(TechniqueDefinition technique, TechniqueDefinition? previous, TechniqueDefinition? following)
    {
        var weight = _options.Emphasis.WeightPercent(technique);
        weight *= (_options.Objective, technique.Cadence) switch
        {
            (WorkoutObjective.Power, TechniqueCadence.Committed) => 2,
            (WorkoutObjective.SpeedAndExplosiveness, TechniqueCadence.Quick) => 2,
            _ => 1,
        };
        if (technique.Category == TechniqueCategory.Footwork || (technique.Category == TechniqueCategory.Defense && _options.Skill != SkillLevel.Beginner))
        {
            weight /= 3;
        }

        // Combinations should usually open from range: with the jab, or else the cross.
        if (previous is null && technique.Category == TechniqueCategory.Punch)
        {
            weight = technique.Id switch { "jab" => weight * 4, "cross" => weight, _ => weight / 3 };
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

    private bool IsSound(ImmutableArray<TechniqueDefinition> combination, int maxLength)
    {
        if (combination.Length < 2 || combination.Length > maxLength)
        {
            return false;
        }

        var committedRun = 0;
        var committedCap = _options.Skill switch { SkillLevel.Beginner => 3, SkillLevel.Intermediate => 4, _ => IsFourLevelOverloadPrefix(combination) ? 6 : 3 };
        for (var i = 0; i < combination.Length; i++)
        {
            var move = combination[i];
            var last = i == combination.Length - 1;
            committedRun = move.Cadence == TechniqueCadence.Committed ? committedRun + 1 : 0;
            if (committedRun > committedCap
                || (i > 0 && !_options.Matrix.IsValid(combination[i - 1].Id, move.Id))
                || (i > 1 && combination[i - 1].Id == move.Id && combination[i - 2].Id == move.Id)
                || (last && move.Category == TechniqueCategory.Defense)
                || (!last && move.Category == TechniqueCategory.Footwork && move.Id is not ("pivot" or "step-back")))
            {
                return false;
            }
        }

        return combination.Count(t => t.IsStrike) >= 2
            && combination.GroupBy(t => t.Id).All(g => g.Count() <= 2)
            && combination.Count(t => t.Category == TechniqueCategory.Defense) <= 1
            && combination.Count(t => t.Category is TechniqueCategory.Kick or TechniqueCategory.Knee) <= 2;
    }

    private static bool IsFourLevelOverloadPrefix(ImmutableArray<TechniqueDefinition> combination)
    {
        string[] source = ["jab", "cross", "lead-hook", "rear-low-kick", "cross", "lead-uppercut", "rear-high-kick"];
        return combination.Length <= source.Length
            && combination.Select((technique, index) => technique.Id == source[index]).All(matches => matches);
    }
}
