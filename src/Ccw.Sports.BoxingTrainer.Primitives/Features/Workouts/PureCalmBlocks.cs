using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Brings a stored or published workout (favourite, curated, history based) up to the rule that the warm-up and cool-down hold no fighting: a block that is not
/// made of its own exercises only is planned again by <see cref="WarmUpCoolDownPlanner"/>; the training rounds are untouched. A changed plan gets a marked id
/// naming its new exercises, so a checkpoint is only resumed on exactly the blocks it was saved for (the exclusions may have changed since); <see cref="PureOptionalBlocks.SourceId"/> gives the original id back. Applied
/// when the Start Workout pop-up opens and when a workout is started without it, before the optional blocks are left out. Pure and deterministic.
/// </summary>
public static class PureCalmBlocks
{
    /// <summary>Appended to the id of a changed plan; starts with a control character no real workout id contains.</summary>
    internal const string Mark = "\u001fcalm";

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
        // The new block keeps the old one's id, which is already unique within the workout.
        var warmUp = oldWarmUp is null ? plan.WarmUp : planner.WarmUp(oldWarmUp.Id, plan.Intensity, oldWarmUp.RestAfter);
        var coolDown = oldCoolDown is null ? plan.CoolDown : planner.CoolDown(oldCoolDown.Id, plan.Intensity);
        var exercises = new[] { warmUp, coolDown }.SelectMany(block => block?.Drills ?? []).SelectMany(drill => drill.Techniques).Select(call => call.TechniqueId);
        return new WorkoutPlan(
            $"{plan.Id}{Mark}{PureWorkoutStyle.StableSeed(string.Join(',', exercises)):x8}", plan.Sport, plan.RulesetId, plan.Objective, plan.SkillLevel, plan.TrainingMode, plan.Intensity, plan.Rounds,
            warmUp,
            coolDown,
            plan.TemplateId, plan.GeneratorVersion, plan.RuleSetVersion, plan.RandomSeed);
    }

    /// <summary>The id without the mark and what follows it.</summary>
    internal static string Unmarked(string planId)
    {
        var mark = planId.IndexOf(Mark, StringComparison.Ordinal);
        return mark < 0 ? planId : planId[..mark];
    }

    private static bool HoldsOnly(RoundPlan block, TechniqueCategory category) =>
        block.Drills.All(drill => drill.Techniques.All(call => call.Category == category));
}
