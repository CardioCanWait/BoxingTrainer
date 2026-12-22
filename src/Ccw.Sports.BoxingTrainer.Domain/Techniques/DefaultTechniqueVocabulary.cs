using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using static Ccw.Sports.BoxingTrainer.Domain.Workouts.SkillLevel;
using static Ccw.Sports.BoxingTrainer.Domain.Workouts.StanceLimb;
using static Ccw.Sports.BoxingTrainer.Domain.Techniques.TechniqueCadence;
using static Ccw.Sports.BoxingTrainer.Domain.Techniques.TechniqueRange;

namespace Ccw.Sports.BoxingTrainer.Domain.Techniques;

/// <summary>
/// Declarative V1 technique vocabulary behind <see cref="TechniqueCatalog.Default"/>. Sport membership here is the
/// superset of a sport's vocabulary; what a particular ruleset actually permits is decided by <see cref="SportRuleset"/>.
/// Audio keys follow the <c>technique.&lt;id&gt;</c> convention shared with the audio manifest. Clinch work is excluded.
/// </summary>
internal static class DefaultTechniqueVocabulary
{
    private static readonly CombatSport[] AllSports = [CombatSport.Boxing, CombatSport.Kickboxing, CombatSport.MuayThai];
    private static readonly CombatSport[] KickSports = [CombatSport.Kickboxing, CombatSport.MuayThai];
    private static readonly CombatSport[] ThaiOnly = [CombatSport.MuayThai];

    /// <summary>The warm-up exercises by group, in the order a warm-up runs them: a gentle start, mobility, strength, then cardio. None needs a side change to be called.</summary>
    public static IReadOnlyList<WarmUpGroup> WarmUpGroups { get; } =
    [
        new(1, ["light-bounce", "march-high-knees"]),
        new(3, ["arm-circles", "arm-swings", "wrist-circles", "torso-twists", "hip-circles", "knee-circles", "side-bends"]),
        new(1, ["bodyweight-squats", "forward-lunges", "side-lunges", "inchworms"]),
        new(2, ["jumping-jacks", "high-knees", "butt-kicks", "side-shuffles", "imaginary-jump-rope"]),
    ];

    /// <summary>
    /// The cool-down exercises, standing ones first and floor ones after them, the order a cool-down keeps. All are symmetrical, so no side change has to be called.
    /// The last one, deep breathing, closes every cool-down.
    /// </summary>
    private static readonly string[] CoolDownIds =
    [
        "neck-rolls", "shoulder-rolls", "chest-stretch", "upper-back-stretch", "standing-forward-fold", "wide-leg-fold", "plank", "cat-cow", "cobra-stretch",
        "childs-pose", "butterfly-stretch", "knees-to-chest", "deep-breathing",
    ];

    public static IReadOnlyList<TechniqueDefinition> Create()
    {
        var list = new List<TechniqueDefinition>();

        // Punches.
        Strike(list, "jab", TechniqueCategory.Punch, LeadHand, TargetLevel.High, Long, 100, Beginner, Quick, true, AllSports);
        Strike(list, "cross", TechniqueCategory.Punch, RearHand, TargetLevel.High, Mid, 90, Beginner, Committed, false, AllSports);
        Strike(list, "lead-hook", TechniqueCategory.Punch, LeadHand, TargetLevel.High, Mid, 60, Beginner, Committed, false, AllSports);
        Strike(list, "rear-hook", TechniqueCategory.Punch, RearHand, TargetLevel.High, Mid, 30, Beginner, Committed, false, AllSports);
        Strike(list, "lead-uppercut", TechniqueCategory.Punch, LeadHand, TargetLevel.High, Close, 30, Beginner, Committed, false, AllSports);
        Strike(list, "rear-uppercut", TechniqueCategory.Punch, RearHand, TargetLevel.High, Close, 30, Beginner, Committed, false, AllSports);
        Strike(list, "body-jab", TechniqueCategory.Punch, LeadHand, TargetLevel.Middle, Long, 25, Beginner, Quick, true, AllSports);
        Strike(list, "body-cross", TechniqueCategory.Punch, RearHand, TargetLevel.Middle, Mid, 25, Beginner, Committed, false, AllSports);
        Strike(list, "lead-body-hook", TechniqueCategory.Punch, LeadHand, TargetLevel.Middle, Mid, 30, Beginner, Committed, false, AllSports);
        Strike(list, "rear-body-hook", TechniqueCategory.Punch, RearHand, TargetLevel.Middle, Mid, 20, Beginner, Committed, false, AllSports);

        // Kicks (teeps included). The switch kick swaps the legs only for the duration of the kick.
        Strike(list, "lead-teep", TechniqueCategory.Kick, LeadLeg, TargetLevel.Middle, Long, 40, Beginner, Quick, true, KickSports, isFrontKick: true);
        Strike(list, "rear-teep", TechniqueCategory.Kick, RearLeg, TargetLevel.Middle, Long, 30, Beginner, Committed, false, KickSports, isFrontKick: true);
        Strike(list, "lead-low-kick", TechniqueCategory.Kick, LeadLeg, TargetLevel.Low, Long, 40, Intermediate, Committed, false, KickSports);
        Strike(list, "rear-low-kick", TechniqueCategory.Kick, RearLeg, TargetLevel.Low, Long, 60, Beginner, Committed, false, KickSports);
        Strike(list, "lead-middle-kick", TechniqueCategory.Kick, LeadLeg, TargetLevel.Middle, Long, 35, Intermediate, Committed, false, KickSports);
        Strike(list, "rear-middle-kick", TechniqueCategory.Kick, RearLeg, TargetLevel.Middle, Long, 60, Beginner, Committed, false, KickSports);
        Strike(list, "lead-high-kick", TechniqueCategory.Kick, LeadLeg, TargetLevel.High, Long, 20, Advanced, Committed, false, KickSports);
        Strike(list, "rear-high-kick", TechniqueCategory.Kick, RearLeg, TargetLevel.High, Long, 25, Advanced, Committed, false, KickSports);
        Strike(list, "switch-kick", TechniqueCategory.Kick, LeadLeg, TargetLevel.Middle, Long, 30, Advanced, Committed, false, KickSports, StanceEffect.Temporary);

        // Strikes thrown with a turn, generated only towards the end of an advanced workout.
        Strike(list, "lead-back-fist", TechniqueCategory.Punch, LeadHand, TargetLevel.High, Mid, 10, Advanced, Committed, false, KickSports, isLateRoundsOnly: true);
        Strike(list, "rear-back-fist", TechniqueCategory.Punch, RearHand, TargetLevel.High, Mid, 10, Advanced, Committed, false, KickSports, isLateRoundsOnly: true);
        Strike(list, "lead-back-kick", TechniqueCategory.Kick, LeadLeg, TargetLevel.Middle, Long, 10, Advanced, Committed, false, KickSports, isLateRoundsOnly: true);
        Strike(list, "rear-back-kick", TechniqueCategory.Kick, RearLeg, TargetLevel.Middle, Long, 10, Advanced, Committed, false, KickSports, isLateRoundsOnly: true);

        // Knees and elbows.
        Strike(list, "lead-knee", TechniqueCategory.Knee, LeadLeg, TargetLevel.Middle, Close, 35, Intermediate, Committed, false, KickSports);
        Strike(list, "rear-knee", TechniqueCategory.Knee, RearLeg, TargetLevel.Middle, Close, 50, Intermediate, Committed, false, KickSports);
        Strike(list, "lead-elbow", TechniqueCategory.Elbow, LeadHand, TargetLevel.High, Close, 25, Intermediate, Committed, false, ThaiOnly);
        Strike(list, "rear-elbow", TechniqueCategory.Elbow, RearHand, TargetLevel.High, Close, 25, Intermediate, Committed, false, ThaiOnly);
        Strike(list, "downward-elbow", TechniqueCategory.Elbow, RearHand, TargetLevel.High, Close, 15, Advanced, Committed, false, ThaiOnly);

        // Defences.
        Defense(list, "slip", [TechniqueCategory.Punch], [TargetLevel.High], 80, Beginner, AllSports);
        Defense(list, "duck", [TechniqueCategory.Punch, TechniqueCategory.Kick], [TargetLevel.High], 50, Beginner, AllSports);
        Defense(list, "roll", [TechniqueCategory.Punch], [TargetLevel.High], 30, Intermediate, AllSports);
        Defense(list, "lean-back", [TechniqueCategory.Punch, TechniqueCategory.Kick], [TargetLevel.High], 25, Intermediate, AllSports);
        Defense(list, "parry", [TechniqueCategory.Punch], [TargetLevel.High, TargetLevel.Middle], 60, Beginner, AllSports);
        Defense(list, "block-high", [TechniqueCategory.Punch, TechniqueCategory.Kick, TechniqueCategory.Elbow], [TargetLevel.High], 60, Beginner, AllSports);
        Defense(list, "block-body", [TechniqueCategory.Punch, TechniqueCategory.Kick, TechniqueCategory.Knee], [TargetLevel.Middle], 50, Beginner, AllSports);
        Defense(list, "check-kick", [TechniqueCategory.Kick], [TargetLevel.Low, TargetLevel.Middle], 40, Beginner, KickSports);
        Defense(list, "evade-low-kick", [TechniqueCategory.Kick], [TargetLevel.Low], 30, Beginner, KickSports);

        // Footwork.
        Move(list, "pivot", 30, Intermediate, false, StanceEffect.None);
        Move(list, "sidestep", 30, Intermediate, false, StanceEffect.None);

        // Conditioning.
        Conditioning(list, "sprawl", 20, Beginner);
        Conditioning(list, "pushup", 15, Beginner);
        Conditioning(list, "squat-jump", 15, Beginner);
        Conditioning(list, "mountain-climber", 15, Beginner);
        Conditioning(list, "burpee", 15, Intermediate);

        // Warm-up movements and cool-down exercises.
        foreach (var id in WarmUpGroups.SelectMany(group => group.TechniqueIds))
        {
            Calm(list, id, TechniqueCategory.WarmUp);
        }

        foreach (var id in CoolDownIds)
        {
            Calm(list, id, TechniqueCategory.CoolDown);
        }

        // Calm exercises only hand-authored blocks use.
        Calm(list, "leg-swings", TechniqueCategory.WarmUp, isAuthoredOnly: true);
        Calm(list, "hip-flexor-stretch", TechniqueCategory.CoolDown, isAuthoredOnly: true);

        return list;
    }

    private static void Strike(List<TechniqueDefinition> list, string id, TechniqueCategory category, StanceLimb limb, TargetLevel level,
        TechniqueRange range, int weight, SkillLevel skill, TechniqueCadence cadence, bool repeatable, CombatSport[] sports,
        StanceEffect effect = StanceEffect.None, bool isFrontKick = false, bool isLateRoundsOnly = false) =>
        list.Add(new TechniqueDefinition(id, category, limb, level, range, weight, Key(id), skill, cadence, effect, repeatable, sports, isFrontKick: isFrontKick, isLateRoundsOnly: isLateRoundsOnly));

    private static void Defense(List<TechniqueDefinition> list, string id, TechniqueCategory[] against, TargetLevel[] levels,
        int weight, SkillLevel skill, CombatSport[] sports) =>
        list.Add(new TechniqueDefinition(id, TechniqueCategory.Defense, None, TargetLevel.None, Mid, weight, Key(id), skill, Quick,
            StanceEffect.None, true, sports, against, levels));

    private static void Move(List<TechniqueDefinition> list, string id, int weight, SkillLevel skill, bool repeatable, StanceEffect effect) =>
        list.Add(new TechniqueDefinition(id, TechniqueCategory.Footwork, None, TargetLevel.None, Mid, weight, Key(id), skill, Quick,
            effect, repeatable, AllSports));

    private static void Conditioning(List<TechniqueDefinition> list, string id, int weight, SkillLevel skill) =>
        list.Add(new TechniqueDefinition(id, TechniqueCategory.Conditioning, None, TargetLevel.None, Mid, weight, Key(id), skill, Committed,
            StanceEffect.None, true, AllSports));

    private static void Calm(List<TechniqueDefinition> list, string id, TechniqueCategory category, bool isAuthoredOnly = false) =>
        list.Add(new TechniqueDefinition(id, category, None, TargetLevel.None, Mid, 15, Key(id), Beginner, Quick,
            StanceEffect.None, true, AllSports, isAuthoredOnly: isAuthoredOnly));

    private static string Key(string id) => "technique." + id;
}
