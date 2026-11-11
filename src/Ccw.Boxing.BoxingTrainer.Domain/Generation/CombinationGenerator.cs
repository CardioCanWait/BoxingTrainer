using System.Collections.Immutable;
using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Generation;

/// <summary>
/// Generates one technically sound combination. It picks a <see cref="CombinationPattern"/> that suits the skill level
/// and objective, instantiates it into slot kinds, pins any required techniques to random positions and then fills the
/// remaining slots depth-first from the <see cref="TransitionMatrix"/>, with weighted candidate order driven by the
/// <see cref="EmphasisProfile"/> and the objective (Power favours committed techniques, Speed favours quick ones). Every
/// adjacent pair is a valid transition, no more committed techniques than the recovery cap follow each other, explicit
/// stance changes occur only when required and are paired so the sequence ends in its starting stance, and loopable
/// sequences flow from last to first. Excluded (level 0) techniques never appear. If no pattern yields a sequence, a
/// guaranteed-valid successor walk is used. The result depends only on the options, request and random stream.
/// </summary>
public sealed class CombinationGenerator
{
    private const int NodeBudget = 5000;
    private readonly GenerationOptions _options;
    private readonly TransitionMatrix _matrix;

    /// <summary>Creates a generator for the given options.</summary>
    public CombinationGenerator(GenerationOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _matrix = options.Matrix;
    }

    /// <summary>Generates a combination satisfying <paramref name="request"/>.</summary>
    public GeneratedCombination Generate(CombinationRequest request, GenerationRandom random)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(random);

        var pins = ExpandRequired(request);
        if (pins.Length > request.MaxLength)
        {
            throw new DomainValidationException("The required techniques do not fit in the maximum combination length.");
        }

        var usable = CombinationGrammar.Patterns
            .Where(p => p.MinimumSkill <= _options.Skill && p.MinLength <= request.MaxLength && p.MaxLength >= request.MinLength && p.MaxLength >= pins.Length)
            .ToList();

        for (var attempt = 0; attempt < 12 && usable.Count > 0; attempt++)
        {
            if (!WeightedPicker.TryPick(random, usable, p => p.PreferredObjectives.Contains(_options.Objective) ? 300 : 100, out var pattern))
            {
                break;
            }

            var slots = Instantiate(pattern, request, pins.Length, random);
            var found = Fill(slots, pins, request, random);
            if (found is not null)
            {
                return new GeneratedCombination(pattern.Name, found.Value);
            }

            usable.Remove(pattern);
        }

        return Fallback(request, pins, random);
    }

    private ImmutableArray<TechniqueDefinition> ExpandRequired(CombinationRequest request)
    {
        var list = new List<TechniqueDefinition>();
        foreach (var technique in request.Required)
        {
            if (!_matrix.Contains(technique.Id))
            {
                throw new DomainValidationException($"Required technique '{technique.Id}' is not available under {_matrix.Ruleset} at {_matrix.Level}.");
            }

            list.Add(technique);
            if (technique.StanceEffect == StanceEffect.Changes)
            {
                list.Add(technique);
            }
        }

        return [.. list];
    }

    private static List<CombinationSlot> Instantiate(CombinationPattern pattern, CombinationRequest request, int pinned, GenerationRandom random)
    {
        var counts = pattern.Phases.Select(p => p.Min).ToArray();
        var total = counts.Sum();
        var target = random.NextInt(Math.Max(Math.Max(request.MinLength, pinned), total), Math.Min(request.MaxLength, pattern.MaxLength));
        while (total < target)
        {
            var open = Enumerable.Range(0, counts.Length).Where(i => counts[i] < pattern.Phases[i].Max).ToList();
            counts[open[random.NextInt(open.Count)]]++;
            total++;
        }

        var slots = new List<CombinationSlot>(total);
        for (var i = 0; i < counts.Length; i++)
        {
            slots.AddRange(Enumerable.Repeat(pattern.Phases[i].Slot, counts[i]));
        }

        return slots;
    }

    private ImmutableArray<TechniqueDefinition>? Fill(List<CombinationSlot> slots, ImmutableArray<TechniqueDefinition> pins, CombinationRequest request, GenerationRandom random)
    {
        var length = slots.Count;
        var pinAt = new TechniqueDefinition?[length];
        var positions = Enumerable.Range(0, length).ToList();
        foreach (var pin in pins)
        {
            var pick = random.NextInt(positions.Count);
            pinAt[positions[pick]] = pin;
            positions.RemoveAt(pick);
        }

        var chosen = new TechniqueDefinition[length];
        var nodes = 0;
        var cap = RecoveryCap();

        bool Search(int index, int committedRun)
        {
            if (index == length)
            {
                return !request.Loopable || _matrix.IsValid(chosen[length - 1].Id, chosen[0].Id);
            }

            foreach (var candidate in Candidates(slots[index], pinAt[index], index == 0 ? null : chosen[index - 1], random))
            {
                if (++nodes > NodeBudget)
                {
                    return false;
                }

                var run = candidate.Cadence == TechniqueCadence.Committed ? committedRun + 1 : 0;
                if (run > cap)
                {
                    continue;
                }

                chosen[index] = candidate;
                if (Search(index + 1, run))
                {
                    return true;
                }
            }

            return false;
        }

        return Search(0, 0) ? [.. chosen] : null;
    }

    private IEnumerable<TechniqueDefinition> Candidates(CombinationSlot slot, TechniqueDefinition? pin, TechniqueDefinition? previous, GenerationRandom random)
    {
        if (pin is not null)
        {
            return previous is null || _matrix.IsValid(previous.Id, pin.Id) ? [pin] : [];
        }

        var pool = (previous is null ? _matrix.Techniques : _matrix.Successors(previous.Id))
            .Where(t => slot.Accepts(t) && t.StanceEffect != StanceEffect.Changes && _options.Emphasis.IsAllowed(t.Id))
            .ToList();
        return WeightedOrder(pool, random);
    }

    private IEnumerable<TechniqueDefinition> WeightedOrder(List<TechniqueDefinition> pool, GenerationRandom random)
    {
        while (pool.Count > 0 && WeightedPicker.TryPick(random, pool, Weight, out var next))
        {
            pool.Remove(next);
            yield return next;
        }
    }

    private int Weight(TechniqueDefinition technique)
    {
        var bias = (_options.Objective, technique.Cadence) switch
        {
            (WorkoutObjective.Power, TechniqueCadence.Committed) => 2,
            (WorkoutObjective.SpeedAndExplosiveness, TechniqueCadence.Quick) => 2,
            _ => 1,
        };
        return _options.Emphasis.WeightPercent(technique) * bias;
    }

    private int RecoveryCap() => _options.Skill == SkillLevel.Advanced ? 3 : 2;

    /// <summary>
    /// Last resort: starts at the first required technique (or a weighted strike), reaches every further required
    /// technique by the shortest valid transition path, then extends with valid strikes up to the minimum length. The
    /// result is always a valid sequence containing the required techniques; it is not guaranteed to be loopable.
    /// </summary>
    private GeneratedCombination Fallback(CombinationRequest request, ImmutableArray<TechniqueDefinition> pins, GenerationRandom random)
    {
        var steps = new List<TechniqueDefinition>();
        if (pins.Length > 0)
        {
            steps.Add(pins[0]);
            foreach (var pin in pins.Skip(1))
            {
                steps.AddRange(ShortestPath(steps[^1], pin));
            }
        }
        else
        {
            var starts = _matrix.Techniques.Where(t => t.IsStrike && _options.Emphasis.IsAllowed(t.Id)).ToList();
            steps.Add(WeightedPicker.TryPick(random, starts, Weight, out var first)
                ? first
                : throw new DomainValidationException("No technique is available to build a combination from the current emphasis settings."));
        }

        while (steps.Count < request.MinLength)
        {
            var pool = _matrix.Successors(steps[^1].Id).Where(t => t.IsStrike && _options.Emphasis.IsAllowed(t.Id)).ToList();
            if (!WeightedPicker.TryPick(random, pool, Weight, out var next))
            {
                break;
            }

            steps.Add(next);
        }

        return new GeneratedCombination("fallback-walk", [.. steps]);
    }

    private List<TechniqueDefinition> ShortestPath(TechniqueDefinition from, TechniqueDefinition to)
    {
        var previous = new Dictionary<string, TechniqueDefinition?> { [from.Id] = null };
        var queue = new Queue<TechniqueDefinition>();
        queue.Enqueue(from);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var next in _matrix.Successors(current.Id).Where(t => _options.Emphasis.IsAllowed(t.Id) || t.Id == to.Id))
            {
                if (previous.ContainsKey(next.Id))
                {
                    continue;
                }

                previous[next.Id] = current;
                if (next.Id == to.Id)
                {
                    var path = new List<TechniqueDefinition>();
                    for (var node = next; node.Id != from.Id; node = previous[node.Id]!)
                    {
                        path.Add(node);
                    }

                    path.Reverse();
                    return path;
                }

                queue.Enqueue(next);
            }
        }

        throw new DomainValidationException($"No valid transition path leads from '{from.Id}' to '{to.Id}'.");
    }
}
