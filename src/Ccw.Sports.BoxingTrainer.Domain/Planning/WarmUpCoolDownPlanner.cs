using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Planning;

/// <summary>
/// Builds the optional warm-up and cooldown blocks as ordinary <see cref="RoundPlan"/>s. The warm-up is up to five thirty second movements (each an exercise
/// drill the engine announces and counts down; the block shrinks with excluded movements) followed by easy called shadow boxing; the cooldown is easy called combinations. Calls use the beginner pace and
/// punches only, or any allowed strike when the athlete excluded every punch. Excluded movements are left out; when nothing at all can be called the warm-up is
/// movements only and there is no cooldown. Lengths always stay within <see cref="WorkoutDurationCaps"/>. Deterministic per matrix, seed, emphasis and intensity.
/// </summary>
public sealed class WarmUpCoolDownPlanner
{
    private const int WarmUpCeiling = 3;
    private const int CoolDownCeiling = 2;
    private const int LongestCall = 3;

    private static readonly TimeSpan ExerciseLength = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan AnnouncementAllowance = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ShadowBoxing = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan SpareCalls = TimeSpan.FromSeconds(15);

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

    /// <summary>Planned warm-up length: the five movements with their announcements and the shadow boxing, within the cap.</summary>
    public static TimeSpan WarmUpDuration(SkillLevel skill, int intensity, WorkoutDurationCaps? caps = null)
    {
        Guard.Defined(skill, nameof(skill));
        Guard.InRange(intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty, nameof(intensity));
        return Min(((ExerciseLength + AnnouncementAllowance) * 5) + ShadowBoxing, (caps ?? WorkoutDurationCaps.Default).MaxWarmUp);
    }

    /// <summary>Planned cooldown length for a workout intensity.</summary>
    public static TimeSpan CoolDownDuration(int intensity, WorkoutDurationCaps? caps = null)
    {
        Guard.InRange(intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty, nameof(intensity));
        return Min(TimeSpan.FromMinutes(intensity >= 7 ? 3 : 2), (caps ?? WorkoutDurationCaps.Default).MaxCoolDown);
    }

    /// <summary>Builds the warm-up block, or null when the athlete excluded everything it could hold.</summary>
    /// <param name="roundId">Identifier of the block; drill ids derive from it.</param>
    /// <param name="workoutIntensity">Intensity of the workout the warm-up belongs to.</param>
    /// <param name="restAfter">Rest between the warm-up and the first training round.</param>
    public RoundPlan? WarmUp(string roundId, int workoutIntensity, TimeSpan restAfter)
    {
        Guard.NotBlank(roundId, nameof(roundId));
        var difficulty = Math.Min(workoutIntensity, WarmUpCeiling);
        var movements = _matrix.Techniques.Where(t => t.Category == TechniqueCategory.WarmUp && _emphasis.IsAllowed(t.Id)).ToList();

        // Excluded movements shorten the block; it is not padded with silence.
        var total = Min(WarmUpDuration(_matrix.Level, workoutIntensity, _caps), ((ExerciseLength + AnnouncementAllowance) * movements.Count) + ShadowBoxing);
        var fitting = Math.Max(0, (int)((total - (ShadowBoxing / 2)) / (ExerciseLength + AnnouncementAllowance)));

        var drills = ImmutableArray.CreateBuilder<DrillPlan>();
        foreach (var movement in movements.Take(fitting))
        {
            drills.Add(new DrillPlan($"{roundId}-d{drills.Count + 1}", WorkoutObjective.Technique, DrillExecutionMode.Conditioning,
                [movement.ToCall()], ExerciseLength, ExerciseLength));
        }

        // The engine starts only the calls that can still be finished, so the plan holds a few more than the time left after full announcements.
        var used = ExerciseLength * drills.Count;
        var calls = Calls(roundId, drills.Count, Min(ShadowBoxing + SpareCalls, total - used), difficulty);

        // With nothing to call, no time is kept for calls.
        var length = calls.Count > 0 ? total : Min(total, (ExerciseLength + AnnouncementAllowance) * drills.Count);
        drills.AddRange(calls);
        return drills.Count == 0 ? null : new RoundPlan(roundId, WorkoutObjective.Technique, length, drills.ToImmutable(), difficulty, restAfter);
    }

    /// <summary>Builds the cooldown block, or null when the athlete excluded everything that could be called.</summary>
    /// <param name="roundId">Identifier of the block; drill ids derive from it.</param>
    /// <param name="workoutIntensity">Intensity of the workout the cooldown belongs to.</param>
    public RoundPlan? CoolDown(string roundId, int workoutIntensity)
    {
        Guard.NotBlank(roundId, nameof(roundId));
        var total = CoolDownDuration(workoutIntensity, _caps);
        var difficulty = Math.Min(workoutIntensity, CoolDownCeiling);
        var drills = Calls(roundId, 0, total, difficulty);
        return drills.Count == 0 ? null : new RoundPlan(roundId, WorkoutObjective.Technique, total, drills, difficulty, TimeSpan.Zero);
    }

    /// <summary>Easy called combinations whose planned slots fill <paramref name="time"/>; empty when no combination is possible.</summary>
    private List<DrillPlan> Calls(string roundId, int drillsBefore, TimeSpan time, int difficulty)
    {
        var matrix = TransitionMatrix.Create(TechniqueCatalog.Default, _matrix.Ruleset, SkillLevel.Beginner);
        foreach (var punchesOnly in new[] { true, false })
        {
            var emphasis = EmphasisProfile.Create(matrix.Techniques.Select(t => KeyValuePair.Create(t.Id,
                !_emphasis.IsAllowed(t.Id) || (punchesOnly ? t.Category != TechniqueCategory.Punch : !t.IsStrike)
                    ? TechniqueEmphasis.Excluded
                    : TechniqueEmphasis.Normal)));
            var options = new GenerationOptions(matrix, WorkoutObjective.Technique, difficulty, _seed, emphasis, TrainingMode.Shadowboxing, allowConditioning: false);
            var flow = new CalledFlowGenerator(options);
            var random = options.CreateRandom("called:" + roundId);
            var drills = new List<DrillPlan>();
            var planned = TimeSpan.Zero;
            try
            {
                while (true)
                {
                    var combination = flow.Next(random, LongestCall);
                    var perform = CallTiming.Perform(combination, options.Skill, difficulty, memorised: false);
                    var slot = CallTiming.PlannedSpeech(combination.Length, options.Skill) + perform;
                    if (planned + slot > time)
                    {
                        return drills;
                    }

                    drills.Add(CalledRoundGenerator.Call(options, $"{roundId}-d{drillsBefore + drills.Count + 1}", combination, slot, perform, isFinisher: false));
                    planned += slot;
                }
            }
            catch (DomainValidationException)
            {
                // No combination of this pool is possible; the wider pool is tried next.
            }
        }

        return [];
    }

    private static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;
}
