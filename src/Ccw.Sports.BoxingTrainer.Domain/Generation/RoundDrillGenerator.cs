using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// Composes one <see cref="RoundPlan"/> from the four drill generators and enforces emphasis level 4: every technique
/// the <see cref="EmphasisProfile"/> marks <see cref="TechniqueEmphasis.Mandatory"/> appears at least once in the round.
/// Mandatory techniques are shared out across the round's non-expansion drills (at most <see cref="PinsPerDrill"/> placements per drill, a
/// stance-changing technique counting twice because it is paired); when the round is too short to host them all it
/// fails with a <see cref="DomainValidationException"/> instead of silently dropping one. Drill rounds mix coach-paced
/// repetition, continuous and individual commands, timed self-paced repetition and progressive expansion according to the
/// objective; interval rounds use one <see cref="IntensityIntervalBlock"/> and fall back to drills when the mandatory techniques
/// cannot be satisfied by its short burst combination. Every drill uses a random stream derived from the seed and its own id, so the
/// round reproduces exactly for identical options, round id and parameters.
/// </summary>
public sealed class RoundDrillGenerator
{
    /// <summary>Most technique placements one drill is asked to host.</summary>
    public const int PinsPerDrill = 2;

    private static readonly TimeSpan TypicalDrill = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan MinimumDrill = TimeSpan.FromSeconds(30);

    private readonly GenerationOptions _options;
    private readonly CoachPacedDrillGenerator _coach;
    private readonly SelfPacedDrillGenerator _selfPaced;
    private readonly ProgressiveExpansionGenerator _expansion;
    private readonly IntensityIntervalGenerator _intervals;

    /// <summary>Creates a generator for the given options.</summary>
    public RoundDrillGenerator(GenerationOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _coach = new CoachPacedDrillGenerator(options);
        _selfPaced = new SelfPacedDrillGenerator(options);
        _expansion = new ProgressiveExpansionGenerator(options);
        _intervals = new IntensityIntervalGenerator(options);
    }

    /// <summary>Generates a round of <paramref name="duration"/>.</summary>
    /// <param name="roundId">Round identifier; drill ids are derived from it.</param>
    /// <param name="duration">Round length; drills together never exceed it.</param>
    /// <param name="restAfter">Rest following the round.</param>
    /// <param name="style">Round structure; <see cref="RoundStyle.Auto"/> chooses from the objective.</param>
    public RoundPlan Generate(string roundId, TimeSpan duration, TimeSpan restAfter, RoundStyle style = RoundStyle.Auto)
    {
        Guard.NotBlank(roundId, nameof(roundId));
        Guard.Positive(duration, nameof(duration));
        Guard.Defined(style, nameof(style));

        var pins = MandatoryPins();
        var resolved = style == RoundStyle.Auto
            ? (_options.Objective is WorkoutObjective.HighIntensityConditioning or WorkoutObjective.Power or WorkoutObjective.SpeedAndExplosiveness ? RoundStyle.Intervals : RoundStyle.Drills)
            : style;

        if (resolved == RoundStyle.Intervals && pins.Count <= PinsPerDrill)
        {
            var block = TryIntervalBlock(roundId, duration, pins);
            if (block is not null)
            {
                return new RoundPlan(roundId, _options.Objective, duration, [block.WorkDrill], _options.Intensity, restAfter, block.Schedule);
            }
        }

        return new RoundPlan(roundId, _options.Objective, duration, BuildDrills(roundId, duration, pins), _options.Intensity, restAfter);
    }

    /// <summary>Builds the interval block; with mandatory techniques, a burst combination that cannot satisfy them yields null so the caller uses drills.</summary>
    private IntensityIntervalBlock? TryIntervalBlock(string roundId, TimeSpan duration, List<(TechniqueDefinition Technique, int Placements)> pins)
    {
        try
        {
            return _intervals.Generate(roundId + "-work", duration, pins.Select(p => p.Technique));
        }
        catch (DomainValidationException) when (pins.Count > 0)
        {
            return null;
        }
    }

    private List<(TechniqueDefinition Technique, int Placements)> MandatoryPins() =>
        [.. _options.Emphasis.MandatoryIds.Select(id => _options.Matrix.Get(id))
            .Select(t => (t, t.StanceEffect == StanceEffect.Changes ? 2 : 1))];

    private ImmutableArray<DrillPlan> BuildDrills(string roundId, TimeSpan duration, List<(TechniqueDefinition Technique, int Placements)> pins)
    {
        var chunks = Chunk(pins);
        var slotCount = (int)Math.Max(1, Math.Round(duration / TypicalDrill));
        while (slotCount > 1 && duration / slotCount < MinimumDrill)
        {
            slotCount--;
        }

        slotCount = Math.Max(slotCount, chunks.Count);
        var slot = TimeSpan.FromSeconds(Math.Floor(duration.TotalSeconds / slotCount / 5d) * 5d);
        if (slot < TimeSpan.FromSeconds(5) || chunks.Count > slotCount)
        {
            throw new DomainValidationException($"Round '{roundId}' of {duration} is too short to host the {pins.Count} mandatory technique(s).");
        }

        var random = _options.CreateRandom("round:" + roundId);
        var drills = ImmutableArray.CreateBuilder<DrillPlan>();
        var index = 0;
        var chunkIndex = 0;
        while (index < slotCount)
        {
            var remaining = slotCount - index;
            var style = ChooseStyle(random, remaining);
            var id = $"{roundId}-d{index + 1}";
            var chunksLeft = chunks.Count - chunkIndex;
            if (style == DrillExecutionMode.CoachPacedRepetition && remaining >= 2 && random.NextInt(2) == 0)
            {
                // Expansion steps must keep every prefix loopable, so mandatory techniques are never pinned into them:
                // only expand when enough other drills remain to host the unplaced mandatory chunks.
                var steps = Math.Min(remaining - chunksLeft, 2 + random.NextInt(3));
                if (steps >= 2)
                {
                    drills.AddRange(_expansion.Generate(id, steps, slot));
                    index += steps;
                    continue;
                }
            }

            IReadOnlyList<TechniqueDefinition> required = chunkIndex < chunks.Count ? chunks[chunkIndex++] : [];
            drills.Add(style == DrillExecutionMode.TimedSelfPacedRepetition
                ? _selfPaced.Generate(id, slot, required)
                : _coach.Generate(id, style, slot, required));
            index++;
        }

        return drills.ToImmutable();
    }

    private static List<List<TechniqueDefinition>> Chunk(List<(TechniqueDefinition Technique, int Placements)> pins)
    {
        var chunks = new List<List<TechniqueDefinition>>();
        var current = new List<TechniqueDefinition>();
        var used = 0;
        foreach (var (technique, placements) in pins)
        {
            if (used + placements > PinsPerDrill && current.Count > 0)
            {
                chunks.Add(current);
                current = [];
                used = 0;
            }

            current.Add(technique);
            used += placements;
        }

        if (current.Count > 0)
        {
            chunks.Add(current);
        }

        return chunks;
    }

    private DrillExecutionMode ChooseStyle(GenerationRandom random, int remainingSlots)
    {
        (DrillExecutionMode Mode, int Weight)[] weights = _options.Objective switch
        {
            WorkoutObjective.Technique => [(DrillExecutionMode.CoachPacedRepetition, 4), (DrillExecutionMode.TimedSelfPacedRepetition, 3), (DrillExecutionMode.IndividualCommands, 2)],
            WorkoutObjective.Coordination => [(DrillExecutionMode.ContinuousSequence, 4), (DrillExecutionMode.CoachPacedRepetition, 3), (DrillExecutionMode.IndividualCommands, 1)],
            WorkoutObjective.FightOriented => [(DrillExecutionMode.ContinuousSequence, 4), (DrillExecutionMode.IndividualCommands, 3), (DrillExecutionMode.CoachPacedRepetition, 1)],
            WorkoutObjective.AerobicConditioning => [(DrillExecutionMode.TimedSelfPacedRepetition, 4), (DrillExecutionMode.CoachPacedRepetition, 2), (DrillExecutionMode.ContinuousSequence, 2)],
            _ => [(DrillExecutionMode.CoachPacedRepetition, 3), (DrillExecutionMode.TimedSelfPacedRepetition, 3), (DrillExecutionMode.ContinuousSequence, 2), (DrillExecutionMode.IndividualCommands, 1)],
        };

        return WeightedPicker.TryPick(random, weights, w => w.Weight, out var pick) ? pick.Mode : DrillExecutionMode.IndividualCommands;
    }
}
