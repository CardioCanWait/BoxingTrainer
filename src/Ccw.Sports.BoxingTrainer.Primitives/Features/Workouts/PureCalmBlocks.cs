using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Brings a stored or published workout (favourite, curated, history based) up to the rule that the warm-up and cool-down hold no fighting: a block that is not
/// made of its own exercises only is planned again by <see cref="WarmUpCoolDownPlanner"/>; the training rounds are untouched. A changed plan gets a marked id,
/// so a checkpoint saved for the old blocks is never resumed on the new ones; <see cref="PureOptionalBlocks.SourceId"/> gives the original id back. Applied
/// when the Start Workout pop-up opens and when a workout is started without it, before the optional blocks are left out. Pure and deterministic.
/// </summary>
public static class PureCalmBlocks
{
    /// <summary>Appended to the id of a changed plan; starts with a control character no real workout id contains.</summary>
    internal const string Mark = "\u001fcalm";

    private const string WarmUpId = "warmup";
    private const string CoolDownId = "cooldown";

    /// <summary>The plan with calm optional blocks; the same instance when it already has them.</summary>
    /// <param name="plan">The workout about to be shown or started.</param>
    /// <param name="excludedTechniqueIds">Exercises the user leaves out.</param>
    public static WorkoutPlan Apply(WorkoutPlan plan, IEnumerable<string> excludedTechniqueIds)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(excludedTechniqueIds);
        var oldWarmUp = plan.WarmUp is { } w && !HoldsOnly(w, TechniqueCategory.WarmUp) ? w : null;
        var oldCoolDown = plan.CoolDown is { } c && !HoldsOnly(c, TechniqueCategory.CoolDown) ? c : null;
        if (oldWarmUp is null && oldCoolDown is null)
        {
            return plan;
        }

        var ruleset = SportRuleset.Find(plan.Sport, plan.RulesetId) ?? SportRuleset.DefaultFor(plan.Sport);
        var planner = new WarmUpCoolDownPlanner(TransitionMatrix.Create(TechniqueCatalog.Default, ruleset, plan.SkillLevel),
            plan.RandomSeed ?? PureWorkoutStyle.StableSeed(plan.Id), emphasis: PureExclusionEmphasis.For(excludedTechniqueIds));
        return new WorkoutPlan(
            plan.Id + Mark, plan.Sport, plan.RulesetId, plan.Objective, plan.SkillLevel, plan.TrainingMode, plan.Intensity, plan.Rounds,
            oldWarmUp is null ? plan.WarmUp : planner.WarmUp(WarmUpId, plan.Intensity, oldWarmUp.RestAfter),
            oldCoolDown is null ? plan.CoolDown : planner.CoolDown(CoolDownId, plan.Intensity),
            plan.TemplateId, plan.GeneratorVersion, plan.RuleSetVersion, plan.RandomSeed);
    }

    private static bool HoldsOnly(RoundPlan block, TechniqueCategory category) =>
        block.Drills.All(drill => drill.Techniques.All(call => call.Category == category));
}
