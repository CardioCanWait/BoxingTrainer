using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Tells the old repetitive workouts (single commands, looped sequences, repeated combinations or long exercise blocks) from today's called ones, and
/// describes how such a workout is planned again with the same shape: sport, ruleset (the sport's default when the stored one is unknown), mode, objective,
/// level, intensity, number of rounds with their focus, round length, rest and the presence of warm-up and cool-down. The excluded techniques stay out, and
/// so does every weapon family the user can switch off (kicks, knees, elbows, defence) that the old workout never used. Used by the favourite workouts
/// service and the workout screen.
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
            DrillExecutionMode.CalledCombination => false,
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
    /// <exception cref="Ccw.Sports.BoxingTrainer.Domain.Workouts.DomainValidationException">The shape of the old workout cannot be planned (for example too many or too short rounds).</exception>
    public static WorkoutPlanRequest RebuildRequest(WorkoutPlan plan, string fallbackSeedSource, IEnumerable<string> excludedTechniqueIds)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(fallbackSeedSource);
        ArgumentNullException.ThrowIfNull(excludedTechniqueIds);
        var used = Drills(plan).SelectMany(drill => drill.Techniques).Select(technique => technique.Category).ToHashSet();
        var unused = Enum.GetValues<RestrictableCategory>().Where(family => !used.Contains(PureCustomWorkoutRequest.ToCategory(family)));
        var excluded = excludedTechniqueIds.Concat(PureCustomWorkoutRequest.RestrictedTechniqueIds(unused)).Distinct(StringComparer.Ordinal);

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
            emphasis: PureExclusionEmphasis.For(excluded),
            roundObjectives: plan.Rounds.Select(round => round.Focus));
    }

    /// <summary>Gives the freshly planned workout the old one's rest between rounds and its template.</summary>
    public static WorkoutPlan KeepShape(WorkoutPlan planned, WorkoutPlan old)
    {
        ArgumentNullException.ThrowIfNull(planned);
        ArgumentNullException.ThrowIfNull(old);
        var rested = old.Rounds.Length > 1 ? PureWorkoutRestOverride.Apply(planned, old.Rounds[0].RestAfter) : planned;
        return new WorkoutPlan(
            rested.Id, rested.Sport, rested.RulesetId, rested.Objective, rested.SkillLevel, rested.TrainingMode, rested.Intensity, rested.Rounds,
            rested.WarmUp, rested.CoolDown, old.TemplateId, rested.GeneratorVersion, rested.RuleSetVersion, rested.RandomSeed);
    }

    private static IEnumerable<DrillPlan> Drills(WorkoutPlan plan) =>
        new[] { plan.WarmUp }.Concat(plan.Rounds).Append(plan.CoolDown).Where(block => block is not null).SelectMany(block => block!.Drills);

    /// <summary>FNV-1a, because the framework's string hash differs from one app start to the next.</summary>
    private static int StableSeed(string text) =>
        unchecked((int)text.Aggregate(2166136261u, (hash, character) => (hash ^ character) * 16777619u));
}
