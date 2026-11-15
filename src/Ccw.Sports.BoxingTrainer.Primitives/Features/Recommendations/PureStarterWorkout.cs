using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Recommendations;

/// <summary>
/// Builds the built-in starter workout for a user without history: three two-minute technique rounds with a minute of rest, using only beginner techniques
/// that the sport's default ruleset allows and the user has not excluded (punches first, then defences, then a kick where the sport has them). Deterministic:
/// techniques are ordered by baseline weight and id. Returns null when the exclusions leave nothing to call, so the caller can fall back to generation.
/// </summary>
public static class PureStarterWorkout
{
    private const int RoundCount = 3;
    private static readonly TimeSpan RoundLength = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan Rest = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan HalfRound = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan CommandInterval = TimeSpan.FromSeconds(4);

    /// <summary>Creates the starter plan, or null when no suitable technique remains.</summary>
    public static WorkoutPlan? Create(CombatSport sport, TrainingMode trainingMode, IEnumerable<string>? excludedTechniqueIds = null)
    {
        var ruleset = SportRuleset.DefaultFor(sport);
        var excluded = new HashSet<string>(excludedTechniqueIds ?? [], StringComparer.Ordinal);
        var pool = ruleset.LegalTechniques(TechniqueCatalog.Default)
            .Where(t => t.MinimumSkill == SkillLevel.Beginner && !excluded.Contains(t.Id))
            .OrderByDescending(t => t.BaselineWeight)
            .ThenBy(t => t.Id, StringComparer.Ordinal)
            .ToList();

        var punches = Take(pool, TechniqueCategory.Punch, 3);
        var kicks = Take(pool, TechniqueCategory.Kick, 1);
        var defences = Take(pool, TechniqueCategory.Defense, 1);
        var strikes = punches.Concat(kicks).ToList();
        if (strikes.Count == 0)
        {
            return null;
        }

        var roundOne = Round(1, [Drill(1, 1, strikes.Take(2)), Drill(1, 2, strikes.Take(3))]);
        var roundTwo = Round(2, [Drill(2, 1, strikes.Take(3).Concat(defences)), Drill(2, 2, strikes.Take(2).Concat(defences))]);
        var roundThree = Round(3, [Drill(3, 1, strikes.Concat(defences)), Drill(3, 2, strikes.Take(3))]);

        return new WorkoutPlan(
            $"starter-{sport.ToString().ToLowerInvariant()}-{trainingMode.ToString().ToLowerInvariant()}",
            sport,
            ruleset.Id,
            WorkoutObjective.Technique,
            SkillLevel.Beginner,
            trainingMode,
            intensity: 3,
            [roundOne, roundTwo, roundThree]);
    }

    private static List<TechniqueCall> Take(List<TechniqueDefinition> pool, TechniqueCategory category, int count) =>
        pool.Where(t => t.Category == category).Take(count).Select(t => t.ToCall()).ToList();

    private static DrillPlan Drill(int round, int index, IEnumerable<TechniqueCall> techniques) =>
        new($"r{round}-d{index}", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, techniques.DistinctBy(t => t.TechniqueId), HalfRound, CommandInterval);

    private static RoundPlan Round(int number, IEnumerable<DrillPlan> drills) =>
        new($"r{number}", WorkoutObjective.Technique, RoundLength, drills, relativeDifficulty: 2, restAfter: number < RoundCount ? Rest : TimeSpan.Zero);
}
