using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Generation;

/// <summary>
/// Generates coach-delivered drills: individually announced techniques, one extended continuous sequence, or a
/// combination the coach repeats at a fixed cadence. Continuous sequences are longer than regular combinations;
/// repetition drills are loopable so the last technique flows into the first when the coach starts the next pass. Command
/// spacing and repeat cadence come from <see cref="DrillTiming"/>. Output depends only on the options, drill id, mode,
/// duration and required techniques.
/// </summary>
public sealed class CoachPacedDrillGenerator : DrillGeneratorBase
{
    private const int MaxSequenceLength = 12;

    /// <summary>Creates a generator for the given options.</summary>
    public CoachPacedDrillGenerator(GenerationOptions options)
        : base(options)
    {
    }

    /// <summary>Generates a drill of <paramref name="mode"/> lasting <paramref name="duration"/>.</summary>
    /// <param name="drillId">Identifier of the drill; also selects its random stream.</param>
    /// <param name="mode">Individual commands, continuous sequence or coach-paced repetition.</param>
    /// <param name="duration">Drill length; must cover at least one pass.</param>
    /// <param name="required">Techniques the drill must contain.</param>
    public DrillPlan Generate(string drillId, DrillExecutionMode mode, TimeSpan duration, IEnumerable<TechniqueDefinition>? required = null)
    {
        if (mode is not (DrillExecutionMode.IndividualCommands or DrillExecutionMode.ContinuousSequence or DrillExecutionMode.CoachPacedRepetition))
        {
            throw new DomainValidationException($"{mode} is not a coach-paced mode.");
        }

        var (min, max) = CombinationGrammar.LengthRange(Options);
        var request = mode switch
        {
            DrillExecutionMode.ContinuousSequence => new CombinationRequest(Math.Min(max + 1, MaxSequenceLength), Math.Min(max + 3, MaxSequenceLength), false, required),
            DrillExecutionMode.CoachPacedRepetition => new CombinationRequest(min, max, true, required),
            _ => new CombinationRequest(min, max, false, required),
        };

        var combination = Combinations.Generate(request, RandomFor(drillId));
        var interval = DrillTiming.CommandInterval(Options, combination.Techniques);
        var pass = DrillTiming.PassDuration(combination.Techniques.Length, interval);
        TimeSpan? repeat = null;
        if (mode == DrillExecutionMode.CoachPacedRepetition)
        {
            repeat = DrillTiming.RepeatInterval(combination.Techniques.Length, interval);
            RequireDuration(duration, repeat.Value, "one coach-paced repetition");
        }
        else
        {
            RequireDuration(duration, pass, "one pass through the sequence");
        }

        return new DrillPlan(drillId, Options.Objective, mode, combination.ToCalls(), duration, interval, repeat);
    }
}
