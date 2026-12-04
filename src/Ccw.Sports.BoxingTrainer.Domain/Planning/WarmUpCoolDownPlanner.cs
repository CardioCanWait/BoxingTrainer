using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Planning;

/// <summary>
/// Builds the optional warm-up and cool-down blocks as ordinary <see cref="RoundPlan"/>s of thirty second exercises the engine announces and counts down; neither
/// holds any strike. The warm-up takes a few exercises of every group of
/// <see cref="DefaultTechniqueVocabulary.WarmUpGroups"/>, picked at random from the seed, and runs them in the group order; a group the athlete excluded entirely is
/// not made up for by the others. The cool-down takes a few of the many cool-down exercises, picked at random from
/// the seed so it varies between workouts, keeps them in the standing-to-floor order and closes with deep breathing. Excluded exercises are left out and shorten
/// the block; a block with nothing left is not built. Lengths always stay within <see cref="WorkoutDurationCaps"/>. Deterministic per seed, exclusions and intensity.
/// </summary>
public sealed class WarmUpCoolDownPlanner
{
    private const int WarmUpCeiling = 3;
    private const int CoolDownCeiling = 2;
    private const int WarmUpExercises = 7;
    private const int CoolDownExercises = 4;
    private const int HardCoolDownExercises = 6;
    private const int HardIntensity = 7;
    private const string ClosingExercise = "deep-breathing";

    private static readonly TimeSpan ExerciseLength = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan AnnouncementAllowance = TimeSpan.FromSeconds(3);

    private readonly TransitionMatrix _matrix;
    private readonly int _seed;
    private readonly WorkoutDurationCaps _caps;
    private readonly EmphasisProfile _emphasis;

    /// <summary>Creates a planner for the given matrix (sport, ruleset, skill), seed and the athlete's emphasis.</summary>
    public WarmUpCoolDownPlanner(TransitionMatrix matrix, int seed, WorkoutDurationCaps? caps = null, EmphasisProfile? emphasis = null)
    {
        _matrix = matrix ?? throw new DomainValidationException("matrix must not be null.");
        _seed = seed;
        _caps = caps ?? WorkoutDurationCaps.Default;
        _emphasis = emphasis ?? EmphasisProfile.Default;
    }

    /// <summary>Planned warm-up length: every movement with its announcement, within the cap.</summary>
    public static TimeSpan WarmUpDuration(SkillLevel skill, int intensity, WorkoutDurationCaps? caps = null)
    {
        Guard.Defined(skill, nameof(skill));
        Guard.InRange(intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty, nameof(intensity));
        return Min(Length(WarmUpExercises), (caps ?? WorkoutDurationCaps.Default).MaxWarmUp);
    }

    /// <summary>Planned cooldown length for a workout intensity.</summary>
    public static TimeSpan CoolDownDuration(int intensity, WorkoutDurationCaps? caps = null)
    {
        Guard.InRange(intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty, nameof(intensity));
        return Min(Length(CoolDownCount(intensity)), (caps ?? WorkoutDurationCaps.Default).MaxCoolDown);
    }

    /// <summary>Builds the warm-up block, or null when the athlete excluded every movement.</summary>
    /// <param name="roundId">Identifier of the block; drill ids derive from it.</param>
    /// <param name="workoutIntensity">Intensity of the workout the warm-up belongs to.</param>
    /// <param name="restAfter">Rest between the warm-up and the first training round.</param>
    public RoundPlan? WarmUp(string roundId, int workoutIntensity, TimeSpan restAfter)
    {
        Guard.NotBlank(roundId, nameof(roundId));
        var fitting = Fitting(WarmUpDuration(_matrix.Level, workoutIntensity, _caps));
        var allowed = Allowed(TechniqueCategory.WarmUp).ToDictionary(t => t.Id, StringComparer.Ordinal);
        var random = new GenerationRandom(_seed).Fork("warmup");
        var picked = DefaultTechniqueVocabulary.WarmUpGroups
            .SelectMany(group => Pick([.. group.TechniqueIds.Where(allowed.ContainsKey)], group.Picks, random))
            .Select(id => allowed[id]);
        return Block(roundId, [.. picked.Take(fitting)], Math.Min(workoutIntensity, WarmUpCeiling), restAfter);
    }

    /// <summary>Builds the cooldown block, or null when the athlete excluded every cool-down exercise.</summary>
    /// <param name="roundId">Identifier of the block; drill ids derive from it.</param>
    /// <param name="workoutIntensity">Intensity of the workout the cooldown belongs to.</param>
    public RoundPlan? CoolDown(string roundId, int workoutIntensity)
    {
        Guard.NotBlank(roundId, nameof(roundId));
        var fitting = Fitting(CoolDownDuration(workoutIntensity, _caps));
        var exercises = Allowed(TechniqueCategory.CoolDown);
        var closing = exercises.Where(t => t.Id == ClosingExercise).ToList();
        var pool = exercises.Where(t => t.Id != ClosingExercise).ToList();

        var random = new GenerationRandom(_seed).Fork("cooldown");
        return Block(roundId, [.. Pick(pool, fitting - closing.Count, random), .. closing.Take(fitting)], Math.Min(workoutIntensity, CoolDownCeiling), TimeSpan.Zero);
    }

    /// <summary>Up to <paramref name="wanted"/> different items of the pool picked at random, in the pool's order.</summary>
    private static IEnumerable<T> Pick<T>(IReadOnlyList<T> pool, int wanted, GenerationRandom random)
    {
        var picked = new HashSet<int>();
        while (picked.Count < Math.Min(pool.Count, wanted))
        {
            picked.Add(random.NextInt(pool.Count));
        }

        return picked.Order().Select(index => pool[index]);
    }

    private static int CoolDownCount(int intensity) => intensity >= HardIntensity ? HardCoolDownExercises : CoolDownExercises;

    private static TimeSpan Length(int exercises) => (ExerciseLength + AnnouncementAllowance) * exercises;

    private static int Fitting(TimeSpan time) => (int)(time / (ExerciseLength + AnnouncementAllowance));

    private List<TechniqueDefinition> Allowed(TechniqueCategory category) =>
        [.. _matrix.Techniques.Where(t => t.Category == category && _emphasis.IsAllowed(t.Id))];

    private static RoundPlan? Block(string roundId, IReadOnlyList<TechniqueDefinition> exercises, int difficulty, TimeSpan restAfter)
    {
        if (exercises.Count == 0)
        {
            return null;
        }

        var drills = exercises.Select((exercise, index) => new DrillPlan($"{roundId}-d{index + 1}", WorkoutObjective.Technique, DrillExecutionMode.Conditioning,
            [exercise.ToCall()], ExerciseLength, ExerciseLength));
        return new RoundPlan(roundId, WorkoutObjective.Technique, Length(exercises.Count), [.. drills], difficulty, restAfter);
    }

    private static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;
}
