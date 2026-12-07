using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// Generates the flow of combinations a coach calls one after another. Instead of drilling one combination, most calls are made from the previous one: a move
/// is added at the end or the front, the combination is shortened to its opening or ending, one move is swapped, or a kept move opens a new ending; every few
/// calls a fresh idea starts. Every call uses valid transitions, has at least two strikes, never repeats a move three times in a row or more than twice, holds
/// at most two kicks or knees and one defence (never at the end), keeps footwork to the end, limits committed moves in a row, and is different from the last
/// few calls; the history rules relax only when the technique pool is too small for them. Selection favours the baseline weights scaled by the user's emphasis,
/// alternating sides and opening with the jab. Excluded techniques never appear. One instance serves one round; <see cref="CalledRoundGenerator"/> owns it.
/// The output depends only on the options, the random stream and the calls made before.
/// </summary>
public sealed class CalledFlowGenerator
{
    private const int Attempts = 400;
    private const int RecentCalls = 6;
    private const int CallsPerCombination = 2;

    private static readonly string[] Defences = ["slip", "duck", "roll", "parry", "check-kick", "evade-low-kick"];
    private const string Retreat = "step-back";

    private readonly GenerationOptions _options;
    private readonly ImmutableArray<TechniqueDefinition> _pool;
    private readonly List<ImmutableArray<TechniqueDefinition>> _history = [];
    private readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);
    private ImmutableArray<TechniqueDefinition> _current = [];
    private int _chainLeft;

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
            var fresh = _chainLeft <= 0 || _current.IsEmpty || attempt > Attempts / 3;
            var candidate = fresh ? Seed(random, 2 + random.NextInt(Math.Min(2, maxLength - 1))) : Mutate(random, maxLength);
            if (candidate is not { } combination || !IsSound(combination, maxLength))
            {
                continue;
            }

            fallback = combination;
            var recent = attempt > Attempts * 3 / 4 ? 1 : RecentCalls;
            var cap = attempt > Attempts / 2 ? CallsPerCombination * 2 : CallsPerCombination;
            if (!_history.TakeLast(recent).Any(h => h.SequenceEqual(combination)) && _counts.GetValueOrDefault(Key(combination)) < cap)
            {
                return Take(combination, fresh ? 5 + random.NextInt(3) : null);
            }
        }

        return Take(fallback ?? throw new DomainValidationException($"The available techniques allow no combination under {_options.Matrix.Ruleset} at {_options.Skill}."), null);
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
                return Take(combination, 5);
            }
        }

        return null;
    }

    private ImmutableArray<TechniqueDefinition> Take(ImmutableArray<TechniqueDefinition> combination, int? newChainLength)
    {
        if (newChainLength is { } length)
        {
            _chainLeft = length;
        }

        _chainLeft--;
        _current = combination;
        _history.Add(combination);
        _counts[Key(combination)] = _counts.GetValueOrDefault(Key(combination)) + 1;
        return combination;
    }

    private static string Key(ImmutableArray<TechniqueDefinition> combination) => string.Join(' ', combination.Select(t => t.Id));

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

    private ImmutableArray<TechniqueDefinition>? Mutate(GenerationRandom random, int maxLength)
    {
        var n = _current.Length;
        (int Weight, Func<ImmutableArray<TechniqueDefinition>?> Apply)[] operations =
        [
            // Add a move at the end, or at the front.
            (n < maxLength ? 4 : 0, () => Pick(random, _current[^1], null) is { } tail ? _current.Add(tail) : null),
            (n < maxLength ? 4 : 0, () => Pick(random, null, _current[0]) is { } head ? _current.Insert(0, head) : null),
            // Shorten to the opening or the ending, more often when the combination cannot grow.
            (n >= 3 ? (n >= maxLength ? 6 : 2) : 0, () => Shorten(random)),
            // Swap one move.
            (2, () => Swap(random)),
            // One move of the current combination opens a new ending.
            (1, () => Remix(random)),
        ];
        return WeightedPicker.TryPick(random, operations, o => o.Weight, out var operation) ? operation.Apply() : null;
    }

    private ImmutableArray<TechniqueDefinition> Shorten(GenerationRandom random)
    {
        var keep = 2 + random.NextInt(Math.Max(1, _current.Length - 2));
        return random.NextInt(2) == 0 ? [.. _current.Take(keep)] : [.. _current.TakeLast(keep)];
    }

    private ImmutableArray<TechniqueDefinition>? Swap(GenerationRandom random)
    {
        var i = random.NextInt(_current.Length);
        var replacement = Pick(random, i == 0 ? null : _current[i - 1], i == _current.Length - 1 ? null : _current[i + 1]);
        return replacement is null ? null : _current.SetItem(i, replacement);
    }

    private ImmutableArray<TechniqueDefinition>? Remix(GenerationRandom random)
    {
        var anchor = _current[random.NextInt(_current.Length)];
        var second = Pick(random, anchor, null);
        var third = second is null ? null : Pick(random, second, null);
        return second is null || third is null ? null : [anchor, second, third];
    }

    private TechniqueDefinition? Pick(GenerationRandom random, TechniqueDefinition? previous, TechniqueDefinition? following)
    {
        var candidates = _pool.Where(t => (previous is null || _options.Matrix.IsValid(previous.Id, t.Id))
            && (following is null || _options.Matrix.IsValid(t.Id, following.Id))).ToList();
        return WeightedPicker.TryPick(random, candidates, t => Weight(t, previous, following), out var picked) ? picked : null;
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
