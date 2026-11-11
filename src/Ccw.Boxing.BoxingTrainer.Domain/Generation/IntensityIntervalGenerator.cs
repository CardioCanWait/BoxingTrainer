using Ccw.Boxing.BoxingTrainer.Domain.Techniques;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Generation;

/// <summary>
/// Generates Intensity Intervals: a work/rest <see cref="IntervalSchedule"/> sized to a block duration plus the effort
/// drill used in every work period. Work length and the rest-to-work ratio follow the objective (explosive speed and
/// power efforts are short with long rests, high-intensity conditioning is balanced, aerobic work is long with brief rests),
/// intensity lengthens work and shortens rest, and beginners get proportionally more rest, so recovery stays realistic.
/// The work drill is a short loopable striking combination at the objective's pace, or, for conditioning-oriented
/// objectives when conditioning is permitted, sometimes a single conditioning exercise. Deterministic per options, drill id
/// and duration. The ratios are data only and make no physiological claim.
/// </summary>
public sealed class IntensityIntervalGenerator : DrillGeneratorBase
{
    private static readonly TimeSpan MinRest = TimeSpan.FromSeconds(5);

    /// <summary>Creates a generator for the given options.</summary>
    public IntensityIntervalGenerator(GenerationOptions options)
        : base(options)
    {
    }

    /// <summary>Work and rest periods for the options (before fitting to a duration).</summary>
    public static (TimeSpan Work, TimeSpan Recovery) Periods(GenerationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var (workSeconds, restRatio) = options.Objective switch
        {
            WorkoutObjective.SpeedAndExplosiveness => (12, 3.0),
            WorkoutObjective.Power => (10, 4.0),
            WorkoutObjective.HighIntensityConditioning => (30, 1.0),
            WorkoutObjective.AerobicConditioning => (90, 0.25),
            WorkoutObjective.FightOriented => (45, 1.0),
            _ => (30, 1.5),
        };

        var work = RoundToFive(workSeconds * (70 + (6 * options.Intensity)) / 100d);
        var rest = work * restRatio * (150 - (10 * options.Intensity)) / 100d * (options.Skill == SkillLevel.Beginner ? 1.5 : 1.0);
        var restSpan = TimeSpan.FromSeconds(RoundToFive(rest));
        return (TimeSpan.FromSeconds(work), restSpan < MinRest ? MinRest : restSpan);
    }

    /// <summary>Generates a block that fits <paramref name="blockDuration"/>.</summary>
    /// <param name="drillId">Identifier of the work drill; also selects the random stream.</param>
    /// <param name="blockDuration">Total time available; at least one work period.</param>
    /// <param name="required">Techniques the work drill must contain (striking combinations only).</param>
    public IntensityIntervalBlock Generate(string drillId, TimeSpan blockDuration, IEnumerable<TechniqueDefinition>? required = null)
    {
        var (work, rest) = Periods(Options);
        var requiredList = (required ?? []).ToList();
        RequireDuration(blockDuration, TimeSpan.FromSeconds(5), "the shortest work period");
        if (work > blockDuration)
        {
            work = RoundDownToFive(blockDuration);
        }

        var random = RandomFor(drillId);
        var useConditioning = requiredList.Count == 0 && Options.AllowConditioning
            && Options.Objective is WorkoutObjective.HighIntensityConditioning or WorkoutObjective.MixedConditioning
            && random.NextInt(2) == 0;

        IReadOnlyList<TechniqueCall> calls;
        TimeSpan interval;
        var exercise = useConditioning ? PickConditioning(random) : null;
        if (exercise is not null)
        {
            calls = [exercise.ToCall()];
            interval = work;
        }
        else
        {
            var (min, _) = CombinationGrammar.LengthRange(Options);
            var request = new CombinationRequest(2, Math.Max(3, min), true, requiredList);
            var combination = Combinations.Generate(request, random);
            interval = DrillTiming.CommandInterval(Options, combination.Techniques);
            var pass = DrillTiming.PassDuration(combination.Techniques.Length, interval);
            if (pass > work)
            {
                work = RoundUpToFive(pass);
                if (work > blockDuration)
                {
                    work = DrillTiming.RoundUp(pass);
                }

                RequireDuration(blockDuration, work, "one pass of the burst combination");
            }

            calls = combination.ToCalls();
        }

        var repetitions = (int)Math.Max(1, Math.Floor((blockDuration + rest).TotalSeconds / (work + rest).TotalSeconds));
        var schedule = new IntervalSchedule(work, rest, repetitions);
        return new IntensityIntervalBlock(schedule, new DrillPlan(drillId, Options.Objective, DrillExecutionMode.Conditioning, calls, work, interval > work ? work : interval));
    }

    private TechniqueDefinition? PickConditioning(GenerationRandom random)
    {
        var pool = Options.Matrix.Techniques.Where(t => t.Category == TechniqueCategory.Conditioning && Options.Emphasis.IsAllowed(t.Id)).ToList();
        return WeightedPicker.TryPick(random, pool, Options.Emphasis.WeightPercent, out var picked) ? picked : null;
    }

    private static int RoundToFive(double seconds) => Math.Max(5, (int)(Math.Round(seconds / 5d) * 5d));

    private static TimeSpan RoundUpToFive(TimeSpan span) => TimeSpan.FromSeconds(Math.Ceiling(span.TotalSeconds / 5d) * 5d);

    private static TimeSpan RoundDownToFive(TimeSpan span) => TimeSpan.FromSeconds(Math.Max(5, Math.Floor(span.TotalSeconds / 5d) * 5d));
}
