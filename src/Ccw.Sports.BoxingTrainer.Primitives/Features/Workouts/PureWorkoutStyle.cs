using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Tells the old repetitive workouts (single commands, looped sequences, repeated combinations or long exercise blocks) from today's called ones, and
/// describes how such a workout is planned again with the same shape: sport, ruleset (the sport's default when the stored one is unknown), mode, objective,
/// level, intensity, number of rounds with their focus, round length, every rest and the presence of warm-up and cool-down. The excluded techniques stay
/// out; every other weapon the ruleset and level allow may be used. Used by the favourite workouts service and the workout screen.
/// </summary>
public static class PureWorkoutStyle
{
    private const string RebuiltSuffix = "-called";
    private static readonly TimeSpan LongestRepeatedBlock = TimeSpan.FromSeconds(30);

    /// <summary>Whether the plan repeats one thing for longer than today's workouts do and should be planned again.</summary>
    public static bool NeedsUpgrade(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return Drills(plan).Any(drill => drill.ExecutionMode switch
        {
            DrillExecutionMode.CalledCombination => drill.IsFinisher && drill.Duration > LongestRepeatedBlock,
            DrillExecutionMode.Conditioning => drill.Duration > LongestRepeatedBlock,
            _ => true,
        });
    }

    /// <summary>The id of the rebuilt plan; it differs from the old one so that a checkpoint of the old workout is never resumed on the new one.</summary>
    public static string RebuiltId(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan.Id + RebuiltSuffix;
    }

    /// <summary>The request that plans <paramref name="plan"/> again.</summary>
    /// <param name="plan">The old workout.</param>
    /// <param name="fallbackSeedSource">Stable text the seed is derived from when the workout stores none.</param>
    /// <param name="excludedTechniqueIds">Techniques the user leaves out.</param>
    /// <exception cref="Ccw.Sports.BoxingTrainer.Domain.Workouts.DomainValidationException">The shape of the old workout cannot be planned (for example too many or too short rounds, or rounds of different lengths).</exception>
    public static WorkoutPlanRequest RebuildRequest(WorkoutPlan plan, string fallbackSeedSource, IEnumerable<string> excludedTechniqueIds)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(fallbackSeedSource);
        ArgumentNullException.ThrowIfNull(excludedTechniqueIds);
        if (plan.Rounds.Any(round => round.Duration != plan.Rounds[0].Duration))
        {
            throw new DomainValidationException($"Workout '{plan.Id}' has rounds of different lengths, which the planner cannot repeat.");
        }

        return new WorkoutPlanRequest(
            plan.Sport,
            plan.SkillLevel,
            plan.Objective,
            ProgressionStrategy.IndependentFocusRounds,
            plan.Rounds.Length,
            plan.Rounds[0].Duration,
            plan.Intensity,
            plan.RandomSeed ?? StableSeed(fallbackSeedSource),
            SportRuleset.Find(plan.Sport, plan.RulesetId)?.Id,
            plan.TrainingMode,
            includeWarmUp: plan.WarmUp is not null,
            includeCoolDown: plan.CoolDown is not null,
            emphasis: PureExclusionEmphasis.For(excludedTechniqueIds),
            roundObjectives: plan.Rounds.Select(round => round.Focus));
    }

    /// <summary>Gives the freshly planned workout (same number of rounds) the old one's rest after the warm-up and after every round, and its template.</summary>
    public static WorkoutPlan KeepShape(WorkoutPlan planned, WorkoutPlan old)
    {
        ArgumentNullException.ThrowIfNull(planned);
        ArgumentNullException.ThrowIfNull(old);
        return new WorkoutPlan(
            planned.Id, planned.Sport, planned.RulesetId, planned.Objective, planned.SkillLevel, planned.TrainingMode, planned.Intensity,
            planned.Rounds.Zip(old.Rounds, (round, before) => WithRest(round, before.RestAfter)),
            planned.WarmUp is { } warmUp && old.WarmUp is { } oldWarmUp ? WithRest(warmUp, oldWarmUp.RestAfter) : planned.WarmUp,
            planned.CoolDown, old.TemplateId, planned.GeneratorVersion, planned.RuleSetVersion, planned.RandomSeed);
    }

    private static RoundPlan WithRest(RoundPlan round, TimeSpan rest) =>
        new(round.Id, round.Focus, round.Duration, round.Drills, round.RelativeDifficulty, rest, round.Intervals);

    private static IEnumerable<DrillPlan> Drills(WorkoutPlan plan) =>
        new[] { plan.WarmUp }.Concat(plan.Rounds).Append(plan.CoolDown).Where(block => block is not null).SelectMany(block => block!.Drills);

    /// <summary>FNV-1a, because the framework's string hash differs from one app start to the next.</summary>
    private static int StableSeed(string text) =>
        unchecked((int)text.Aggregate(2166136261u, (hash, character) => (hash ^ character) * 16777619u));
}
