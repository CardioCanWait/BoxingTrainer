using System.Collections.Immutable;
using Ccw.Boxing.BoxingTrainer.Domain.Generation;
using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Planning;

/// <summary>
/// Builds the optional warm-up and cooldown blocks as ordinary <see cref="RoundPlan"/>s. The warm-up is easy shadowboxing with simple combinations whose
/// intensity rises from the lowest level in steps up to a low ceiling (never above the workout's own intensity); the cooldown mirrors it with reduced
/// striking pace stepping down to the lowest level. Both are made of self-paced repetition drills from <see cref="SelfPacedDrillGenerator"/> with no
/// conditioning exercises and no tutorial content. Lengths grow slightly for beginners (warm-up) and for high-intensity workouts, always within
/// <see cref="WorkoutDurationCaps"/>. Deterministic per matrix, seed and workout intensity.
/// </summary>
public sealed class WarmUpCoolDownPlanner
{
    private const int WarmUpSteps = 3;
    private const int CoolDownSteps = 2;
    private const int CeilingIntensity = 4;

    private readonly TransitionMatrix _matrix;
    private readonly int _seed;
    private readonly WorkoutDurationCaps _caps;

    /// <summary>Creates a planner for the given matrix (sport, ruleset, skill) and seed.</summary>
    public WarmUpCoolDownPlanner(TransitionMatrix matrix, int seed, WorkoutDurationCaps? caps = null)
    {
        _matrix = matrix ?? throw new DomainValidationException("matrix must not be null.");
        _seed = seed;
        _caps = caps ?? WorkoutDurationCaps.Default;
    }

    /// <summary>Planned warm-up length for a skill level and workout intensity.</summary>
    public static TimeSpan WarmUpDuration(SkillLevel skill, int intensity, WorkoutDurationCaps? caps = null)
    {
        Guard.Defined(skill, nameof(skill));
        Guard.InRange(intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty, nameof(intensity));
        var minutes = (skill == SkillLevel.Beginner ? 4 : 3) + (intensity >= 8 ? 1 : 0);
        return Min(TimeSpan.FromMinutes(minutes), (caps ?? WorkoutDurationCaps.Default).MaxWarmUp);
    }

    /// <summary>Planned cooldown length for a workout intensity.</summary>
    public static TimeSpan CoolDownDuration(int intensity, WorkoutDurationCaps? caps = null)
    {
        Guard.InRange(intensity, RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty, nameof(intensity));
        return Min(TimeSpan.FromMinutes(intensity >= 7 ? 3 : 2), (caps ?? WorkoutDurationCaps.Default).MaxCoolDown);
    }

    /// <summary>Builds the warm-up block.</summary>
    /// <param name="roundId">Identifier of the block; drill ids derive from it.</param>
    /// <param name="workoutIntensity">Intensity of the workout the warm-up belongs to; caps the ramp.</param>
    /// <param name="restAfter">Rest between the warm-up and the first training round.</param>
    public RoundPlan WarmUp(string roundId, int workoutIntensity, TimeSpan restAfter)
    {
        var ceiling = Math.Min(workoutIntensity, CeilingIntensity);
        var levels = Enumerable.Range(0, WarmUpSteps).Select(i => Math.Clamp(1 + i, 1, ceiling)).ToList();
        return Build(roundId, WarmUpDuration(_matrix.Level, workoutIntensity, _caps), levels, restAfter);
    }

    /// <summary>Builds the cooldown block.</summary>
    /// <param name="roundId">Identifier of the block; drill ids derive from it.</param>
    /// <param name="workoutIntensity">Intensity of the workout the cooldown belongs to; caps the starting pace.</param>
    public RoundPlan CoolDown(string roundId, int workoutIntensity)
    {
        var ceiling = Math.Min(workoutIntensity, 2);
        var levels = Enumerable.Range(0, CoolDownSteps).Select(i => Math.Clamp(2 - i, 1, ceiling)).ToList();
        return Build(roundId, CoolDownDuration(workoutIntensity, _caps), levels, TimeSpan.Zero);
    }

    private RoundPlan Build(string roundId, TimeSpan total, IReadOnlyList<int> levels, TimeSpan restAfter)
    {
        Guard.NotBlank(roundId, nameof(roundId));
        var slot = TimeSpan.FromSeconds(Math.Floor(total.TotalSeconds / levels.Count / 5d) * 5d);
        var drills = ImmutableArray.CreateBuilder<DrillPlan>(levels.Count);
        for (var i = 0; i < levels.Count; i++)
        {
            var options = new GenerationOptions(_matrix, WorkoutObjective.Technique, levels[i], _seed, trainingMode: TrainingMode.Shadowboxing, allowConditioning: false);
            drills.Add(new SelfPacedDrillGenerator(options).Generate($"{roundId}-d{i + 1}", slot));
        }

        return new RoundPlan(roundId, WorkoutObjective.Technique, slot * levels.Count, drills.ToImmutable(), levels.Max(), restAfter);
    }

    private static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;
}
