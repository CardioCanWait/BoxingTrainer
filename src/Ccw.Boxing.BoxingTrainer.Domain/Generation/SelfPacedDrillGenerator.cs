using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Generation;

/// <summary>
/// Generates timed self-paced repetition drills: a loopable combination the user repeats alone for the given time while
/// the coach stays silent. No repetition count is ever produced (the drill is purely time-based). The command interval
/// records the intended pace for pace adjustments; it is never used to announce techniques. Deterministic per options,
/// drill id, duration and required techniques.
/// </summary>
public sealed class SelfPacedDrillGenerator : DrillGeneratorBase
{
    /// <summary>Creates a generator for the given options.</summary>
    public SelfPacedDrillGenerator(GenerationOptions options)
        : base(options)
    {
    }

    /// <summary>Generates a self-paced repetition drill lasting <paramref name="duration"/>.</summary>
    public DrillPlan Generate(string drillId, TimeSpan duration, IEnumerable<TechniqueDefinition>? required = null)
    {
        var request = CombinationRequest.Default(Options, loopable: true, required);
        var combination = Combinations.Generate(request, RandomFor(drillId));
        var interval = DrillTiming.CommandInterval(Options, combination.Techniques);
        RequireDuration(duration, DrillTiming.PassDuration(combination.Techniques.Length, interval), "one pass through the combination");
        return new DrillPlan(drillId, Options.Objective, DrillExecutionMode.TimedSelfPacedRepetition, combination.ToCalls(), duration, interval);
    }
}
