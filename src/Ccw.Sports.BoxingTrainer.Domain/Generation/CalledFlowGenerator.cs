using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// Generates the flow of combinations a coach calls one after another. Each combination is repeated for several calls before one move is added to extend it;
/// when it reaches the requested length or cannot be extended legally, a new two-move combination starts. Every call uses valid transitions, has at least two
/// strikes, never repeats a move three times in a row or more than twice, holds
/// at most two kicks or knees and one defence (never at the end), keeps footwork to the end and limits committed moves in a row. A fresh combination avoids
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

    private readonly GenerationOptions _options;
    private readonly ImmutableArray<TechniqueDefinition> _pool;
    private readonly List<ImmutableArray<TechniqueDefinition>> _history = [];
    private ImmutableArray<TechniqueDefinition> _current = [];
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
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            if (_stageCallsRemaining > 0)
            {
                _stageCallsRemaining--;
                return Record(_current);
            }

            var extending = !_current.IsEmpty && _current.Length < maxLength;
            var candidate = extending
                ? Extend(random, maxLength)
                : Seed(random, 2);

            // If no legal extension exists, start a new combination instead.
            if (extending && candidate is null)
            {
                extending = false;
                candidate = Seed(random, 2);
            }

            if (candidate is not { } combination || !IsSound(combination, maxLength))
            {
                continue;
            }

            fallback = combination;
            if (extending || !_history.TakeLast(RecentCalls).Any(h => h.SequenceEqual(combination)))
            {
                return StartStage(combination, random);
            }
        }

        return StartStage(fallback ?? throw new DomainValidationException($"The available techniques allow no combination under {_options.Matrix.Ruleset} at {_options.Skill}."), random);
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
                return StartStage(combination, random);
            }
        }

        return null;
    }

    private ImmutableArray<TechniqueDefinition> StartStage(ImmutableArray<TechniqueDefinition> combination, GenerationRandom random)
    {
        _stageCallsRemaining = combination.Length switch
        {
            <= 2 => 2 + random.NextInt(2),
            <= 4 => 3 + random.NextInt(3),
            _ => 2 + random.NextInt(2),
        } - 1;
        _current = combination;
        return Record(combination);
    }

    private ImmutableArray<TechniqueDefinition> Record(ImmutableArray<TechniqueDefinition> combination)
    {
        _history.Add(combination);
        return combination;
    }

    private bool IsCallable(TechniqueDefinition technique) =>
        _options.Emphasis.IsAllowed(technique.Id)
        && technique.Category is not (TechniqueCategory.Conditioning or TechniqueCategory.WarmUp or TechniqueCategory.CoolDown)
        && technique.StanceEffect != StanceEffect.Changes
        && (technique.IsStrike || Defences.Contains(technique.Id) || technique.Id == Retreat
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
        var candidates = _pool.Where(t => _options.Matrix.IsValid(previous.Id, t.Id) && IsSound(_current.Add(t), maxLength)).ToList();
        return WeightedPicker.TryPick(random, candidates, t => Weight(t, previous, null), out var picked) ? _current.Add(picked) : null;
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
        var committedCap = _options.Skill == SkillLevel.Advanced ? 3 : 2;
        for (var i = 0; i < combination.Length; i++)
        {
            var move = combination[i];
            var last = i == combination.Length - 1;
            committedRun = move.Cadence == TechniqueCadence.Committed ? committedRun + 1 : 0;
            if (committedRun > committedCap
                || (i > 0 && !_options.Matrix.IsValid(combination[i - 1].Id, move.Id))
                || (i > 1 && combination[i - 1].Id == move.Id && combination[i - 2].Id == move.Id)
                || (last && move.Category == TechniqueCategory.Defense)
                || (!last && move.Category == TechniqueCategory.Footwork))
            {
                return false;
            }
        }

        return combination.Count(t => t.IsStrike) >= 2
            && combination.GroupBy(t => t.Id).All(g => g.Count() <= 2)
            && combination.Count(t => t.Category == TechniqueCategory.Defense) <= 1
            && combination.Count(t => t.Category is TechniqueCategory.Kick or TechniqueCategory.Knee) <= 2;
    }
}
