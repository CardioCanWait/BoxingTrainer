using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// Gives a workout the warm-up of the current draw and brings a stored or published one up to the rule that the warm-up and cool-down hold no fighting. An existing
/// warm-up is always planned again by <see cref="WarmUpCoolDownPlanner"/>, seeded from the workout and the draw, so it changes from one draw to the next and stays
/// the same while the draw does (a workout that can still be continued is rebuilt exactly). A cool-down is planned again only when it is not made of its own
/// exercises or does not last exactly as long as they do (stored with time for announcements); the training rounds are untouched. A changed plan gets a marked id naming its new exercises, so a checkpoint is only resumed on exactly the blocks
/// it was saved for; <see cref="PureOptionalBlocks.SourceId"/> gives the original id back. Applied when the Start Workout pop-up opens and when a workout is started
/// without it, before the optional blocks are left out. Authored plans (<see cref="WorkoutPlan.IsAuthored"/>) keep their blocks as written,
/// so their warm-up does not change between draws and warm-up exclusions do not apply to them. Pure and deterministic.
/// </summary>
public static class PureCalmBlocks
{
    /// <summary>Appended to the id of a changed plan; starts with a control character no real workout id contains.</summary>
    internal const string Mark = "\u001fcalm";

    /// <summary>The plan with the draw's warm-up and a calm cool-down; the same instance when it already has them.</summary>
    /// <param name="plan">The workout about to be shown or started.</param>
    /// <param name="excludedTechniqueIds">Exercises the user leaves out.</param>
    /// <param name="draw">Which warm-up of this workout to take; it moves on after every finished workout.</param>
    public static WorkoutPlan Apply(WorkoutPlan plan, IEnumerable<string> excludedTechniqueIds, int draw = 0)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(excludedTechniqueIds);
        var oldCoolDown = plan.CoolDown is { } c && !(HoldsOnly(c, TechniqueCategory.CoolDown) && LastsItsExercises(c)) ? c : null;
        if (plan.IsAuthored || (plan.WarmUp is null && oldCoolDown is null))
        {
            return plan;
        }

        var ruleset = SportRuleset.Find(plan.Sport, plan.RulesetId) ?? SportRuleset.DefaultFor(plan.Sport);
        var matrix = TransitionMatrix.Create(TechniqueCatalog.Default, ruleset, plan.SkillLevel);
        var emphasis = PureExclusionEmphasis.For(excludedTechniqueIds);
        var source = Unmarked(plan.Id);
        var warmUpPlanner = new WarmUpCoolDownPlanner(matrix, StableSeed($"{source}|{plan.RandomSeed}|{draw}"), emphasis: emphasis);
        var coolDownPlanner = new WarmUpCoolDownPlanner(matrix, plan.RandomSeed ?? StableSeed(source), emphasis: emphasis);
        // The new block keeps the old one's id, which is already unique within the workout.
        var warmUp = plan.WarmUp is { } w ? warmUpPlanner.WarmUp(w.Id, plan.Intensity, w.RestAfter) : null;
        var coolDown = oldCoolDown is null ? plan.CoolDown : coolDownPlanner.CoolDown(oldCoolDown.Id, plan.Intensity);
        if (Equals(warmUp, plan.WarmUp) && Equals(coolDown, plan.CoolDown))
        {
            return plan;
        }

        var exercises = new[] { warmUp, coolDown }.SelectMany(block => block?.Drills ?? []).SelectMany(drill => drill.Techniques).Select(call => call.TechniqueId);
        return new WorkoutPlan(
            $"{source}{Mark}{StableSeed(string.Join(',', exercises)):x8}", plan.Sport, plan.RulesetId, plan.Objective, plan.SkillLevel, plan.TrainingMode, plan.Intensity, plan.Rounds,
            warmUp,
            coolDown,
            plan.TemplateId, plan.GeneratorVersion, plan.RuleSetVersion, plan.RandomSeed, plan.GeneratedAtUtc);
    }

    /// <summary>
    /// The plan whose length a list or pop-up should state: one that <see cref="Apply"/> already prepared stays as it is, with its draw and exclusions; any other is
    /// prepared as a first draw without exclusions.
    /// </summary>
    public static WorkoutPlan Preview(WorkoutPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return plan.Id.Contains(Mark, StringComparison.Ordinal) ? plan : Apply(plan, []);
    }

    /// <summary>The id without the mark and what follows it.</summary>
    internal static string Unmarked(string planId)
    {
        var mark = planId.IndexOf(Mark, StringComparison.Ordinal);
        return mark < 0 ? planId : planId[..mark];
    }

    private static bool LastsItsExercises(RoundPlan block) =>
        block.Duration.Ticks == block.Drills.Sum(drill => drill.Duration.Ticks);

    private static bool HoldsOnly(RoundPlan block, TechniqueCategory category) =>
        block.Drills.All(drill => drill.Techniques.All(call => call.Category == category));

    /// <summary>Stable FNV-1a seed for the deterministic warm-up and cool-down draw.</summary>
    private static int StableSeed(string text) =>
        unchecked((int)text.Aggregate(2166136261u, (hash, character) => (hash ^ character) * 16777619u));
}
