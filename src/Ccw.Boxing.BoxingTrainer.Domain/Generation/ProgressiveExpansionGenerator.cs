using System.Collections.Immutable;
using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Generation;

/// <summary>
/// Generates Progressive Combination Expansion: a chain of coach-paced repetition drills where each drill is the previous
/// one plus one more technique ("jab-cross", "jab-cross-hook", "jab-cross-hook-slip", ...). The final combination is
/// generated once and every step is its prefix, so each step is by construction an extension of the one before; the
/// search additionally requires every prefix to be loopable, because the coach repeats each step back to back. Step
/// timing follows <see cref="DrillTiming"/> for that step's own length, so longer steps are not squeezed. Required
/// techniques appear in the final step. Deterministic per options, id prefix and parameters.
/// </summary>
public sealed class ProgressiveExpansionGenerator : DrillGeneratorBase
{
    /// <summary>Most steps one expansion may have (combination lengths 2 to 12).</summary>
    public const int MaxSteps = 11;

    /// <summary>Creates a generator for the given options.</summary>
    public ProgressiveExpansionGenerator(GenerationOptions options)
        : base(options)
    {
    }

    /// <summary>Generates the steps of one expansion.</summary>
    /// <param name="idPrefix">Prefix of the step drill ids (<c>prefix-1</c>, <c>prefix-2</c>, ...); also selects the random stream.</param>
    /// <param name="stepCount">Number of drills (1 to <see cref="MaxSteps"/>); the first has two techniques.</param>
    /// <param name="stepDuration">Time of every step; must cover one repetition of the longest step.</param>
    /// <param name="required">Techniques the final combination must contain.</param>
    public ImmutableArray<DrillPlan> Generate(string idPrefix, int stepCount, TimeSpan stepDuration, IEnumerable<TechniqueDefinition>? required = null)
    {
        Guard.InRange(stepCount, 1, MaxSteps, nameof(stepCount));
        var finalLength = stepCount + 1;
        var request = new CombinationRequest(finalLength, finalLength, true, required, loopablePrefixes: true);
        var combination = Combinations.Generate(request, RandomFor(idPrefix));

        var steps = ImmutableArray.CreateBuilder<DrillPlan>(stepCount);
        for (var length = 2; length <= finalLength; length++)
        {
            var prefix = combination.Techniques.Take(length).ToImmutableArray();
            var interval = DrillTiming.CommandInterval(Options, prefix);
            var repeat = DrillTiming.RepeatInterval(length, interval);
            RequireDuration(stepDuration, repeat, $"one repetition of step {length - 1}");
            steps.Add(new DrillPlan(
                $"{idPrefix}-{length - 1}",
                Options.Objective,
                DrillExecutionMode.CoachPacedRepetition,
                prefix.Select(t => t.ToCall()),
                stepDuration,
                interval,
                repeat));
        }

        return steps.ToImmutable();
    }
}
