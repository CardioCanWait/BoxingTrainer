using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Planning;

/// <summary>
/// Builds the optional warm-up and cool-down blocks as ordinary <see cref="RoundPlan"/>s of thirty second exercises the engine announces and counts down; neither
/// holds any strike. A block lasts exactly its exercises, because every announcement is spoken inside the exercise time. The warm-up lasts its set length
/// (<see cref="DefaultWarmUpLength"/> unless another is given): its exercises are spread over the groups of <see cref="DefaultTechniqueVocabulary.WarmUpGroups"/>
/// in proportion to their picks, picked at random from the seed, and run in the group order. A group with too few exercises left is made up from the others, and
/// exercises are repeated only when all of them together are too few. The cool-down takes a few of the many cool-down exercises, picked at random from
/// the seed so it varies between workouts, keeps them in the standing-to-floor order and closes with deep breathing. Excluded exercises are left out (they shorten
/// only a cool-down that has too few left); a block with nothing left is not built. Lengths always stay within <see cref="WorkoutDurationCaps"/>. Deterministic per seed, exclusions and intensity.
/// </summary>
public sealed class WarmUpCoolDownPlanner
{
    private const int WarmUpCeiling = 3;
    private const int CoolDownCeiling = 2;
    private const int CoolDownExercises = 4;
    private const int HardCoolDownExercises = 6;
    private const int HardIntensity = 7;
    private const string ClosingExercise = "deep-breathing";

    private static readonly TimeSpan ExerciseLength = TimeSpan.FromSeconds(30);

    /// <summary>How long a warm-up lasts when no other length is asked for.</summary>
    public static readonly TimeSpan DefaultWarmUpLength = TimeSpan.FromMinutes(3);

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

    /// <summary>
    /// Planned warm-up length: the set length, within the cap. A length, like a cap, holds whole thirty second exercises; a set length that does not is refused.
    /// </summary>
    public static TimeSpan WarmUpDuration(SkillLevel skill, int intensity, WorkoutDurationCaps? caps = null, TimeSpan? length = null)
    {
        Guard.Defined(skill, nameof(skill));
        Guard.InRange(intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty, nameof(intensity));
        var set = length ?? DefaultWarmUpLength;
        if (set <= TimeSpan.Zero || set.Ticks % ExerciseLength.Ticks != 0)
        {
            throw new DomainValidationException($"A warm-up length must be a positive multiple of {ExerciseLength} but was {set}.");
        }

        return Length(Fitting(Min(set, (caps ?? WorkoutDurationCaps.Default).MaxWarmUp)));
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
    /// <param name="length">The set length; <see cref="DefaultWarmUpLength"/> when omitted.</param>
    public RoundPlan? WarmUp(string roundId, int workoutIntensity, TimeSpan restAfter, TimeSpan? length = null)
    {
        Guard.NotBlank(roundId, nameof(roundId));
        var wanted = Fitting(WarmUpDuration(_matrix.Level, workoutIntensity, _caps, length));
        var allowed = Allowed(TechniqueCategory.WarmUp).ToDictionary(t => t.Id, StringComparer.Ordinal);
        var groups = DefaultTechniqueVocabulary.WarmUpGroups
            .Select(group => (group.Picks, Ids: (IReadOnlyList<string>)[.. group.TechniqueIds.Where(allowed.ContainsKey)]))
            .ToList();
        var available = groups.Sum(group => group.Ids.Count);
        var random = new GenerationRandom(_seed).Fork("warmup");
        var picked = new List<TechniqueDefinition>(wanted);
        // One pass takes every exercise at most once; a length that needs more than there are goes through the groups again.
        while (available > 0 && picked.Count < wanted)
        {
            var counts = Spread(groups, Math.Min(wanted - picked.Count, available));
            picked.AddRange(groups.SelectMany((group, i) => Pick(group.Ids, counts[i], random)).Select(id => allowed[id]));
        }

        return Block(roundId, picked, Math.Min(workoutIntensity, WarmUpCeiling), restAfter);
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

    /// <summary>
    /// How many exercises each group gives so that together they give <paramref name="total"/> (no more than all of them hold): one at a time, to the group that is
    /// furthest below its share by picks and still has an exercise left, the earlier group on a tie.
    /// </summary>
    private static int[] Spread(IReadOnlyList<(int Picks, IReadOnlyList<string> Ids)> groups, int total)
    {
        var counts = new int[groups.Count];
        var picks = groups.Sum(group => group.Picks);
        for (var taken = 0; taken < total; taken++)
        {
            var next = Enumerable.Range(0, groups.Count)
                .Where(i => counts[i] < groups[i].Ids.Count)
                .MaxBy(i => ((double)total * groups[i].Picks / picks) - counts[i]);
            counts[next]++;
        }

        return counts;
    }

    private static int CoolDownCount(int intensity) => intensity >= HardIntensity ? HardCoolDownExercises : CoolDownExercises;

    private static TimeSpan Length(int exercises) => ExerciseLength * exercises;

    private static int Fitting(TimeSpan time) => (int)(time.Ticks / ExerciseLength.Ticks);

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
