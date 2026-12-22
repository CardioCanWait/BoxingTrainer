using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Planning;

/// <summary>
/// Assembles a complete <see cref="WorkoutPlan"/> (optional warm-up, training rounds with rests, optional cooldown) from a <see cref="WorkoutPlanRequest"/>.
/// Every training round is a flow of called combinations ending in a finisher, built by <see cref="CalledRoundGenerator"/> with every weapon and defence the
/// ruleset and level allow; the first of several rounds calls shorter combinations. With <see cref="ProgressionStrategy.IndependentFocusRounds"/> every round has
/// its own objective (explicit per round or the request objective) at the workout intensity. With <see cref="ProgressionStrategy.TechnicalProgression"/> the
/// rounds map onto six stages whose execution difficulty rises through technique practice to the requested focus. Rest after a round comes from
/// <see cref="RestSchedulePolicy"/> using the round's own intensity, warm-up and cooldown from <see cref="WarmUpCoolDownPlanner"/>. The result is fully
/// deterministic for a request, tries to call every family in <see cref="WorkoutPlanRequest.CoveredCategories"/> at least once and respects <see cref="WorkoutDurationCaps"/>.
/// </summary>
public sealed class WorkoutPlanner
{
    /// <summary>Generator version recorded in planned workouts.</summary>
    public const string GeneratorVersionTag = "workout-planner-2";

    private const int StageCount = 6;
    private static readonly int[] StageIntensityOffset = [-2, -1, -1, 0, 1, 1];

    private readonly TechniqueCatalog _catalog;

    /// <summary>Creates a planner over the default technique catalog.</summary>
    public WorkoutPlanner()
        : this(TechniqueCatalog.Default)
    {
    }

    /// <summary>Creates a planner over a specific technique catalog.</summary>
    public WorkoutPlanner(TechniqueCatalog catalog)
    {
        _catalog = catalog ?? throw new DomainValidationException("catalog must not be null.");
    }

    /// <summary>Plans a workout.</summary>
    /// <param name="request">What to plan.</param>
    /// <param name="workoutId">Identifier of the workout; derived from the request when omitted.</param>
    /// <param name="templateId">Optional template provenance recorded on the resulting plan.</param>
    /// <exception cref="DomainValidationException">The ruleset is unknown, a mandatory technique is unavailable, the techniques allow no combination or the total exceeds the caps.</exception>
    public WorkoutPlan Plan(WorkoutPlanRequest request, string? workoutId = null, string? templateId = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        var ruleset = request.RulesetId is null
            ? SportRuleset.DefaultFor(request.Sport)
            : SportRuleset.Find(request.Sport, request.RulesetId) ?? throw new DomainValidationException($"Unknown ruleset '{request.RulesetId}' for {request.Sport}.");
        var matrix = TransitionMatrix.Create(_catalog, ruleset, request.Skill);
        var unavailable = request.Emphasis.MandatoryIds.FirstOrDefault(mandatory => !matrix.Contains(mandatory));
        if (unavailable is not null)
        {
            throw new DomainValidationException($"Mandatory technique '{unavailable}' is not available under {ruleset} at {request.Skill}.");
        }

        var id = workoutId ?? $"plan-{request.Sport}-{ruleset.Id}-{request.Strategy}-{request.Seed}".ToLowerInvariant();

        var warmUpCoolDown = new WarmUpCoolDownPlanner(matrix, request.Seed, request.Caps, request.Emphasis);
        var rounds = request.Strategy == ProgressionStrategy.TechnicalProgression ? Progression(request, matrix) : Independent(request, matrix);

        var warmUp = request.IncludeWarmUp ? warmUpCoolDown.WarmUp("warmup", request.Intensity, RestSchedulePolicy.TransitionRest) : null;
        var coolDown = request.IncludeCoolDown ? warmUpCoolDown.CoolDown("cooldown", request.Intensity) : null;

        var plan = new WorkoutPlan(
            id,
            request.Sport,
            ruleset.Id,
            request.Objective,
            request.Skill,
            request.TrainingMode,
            request.Intensity,
            rounds,
            warmUp,
            coolDown,
            templateId: templateId,
            generatorVersion: GeneratorVersionTag,
            randomSeed: request.Seed);

        if (plan.TotalDuration > request.Caps.MaxWorkout)
        {
            throw new DomainValidationException($"The planned workout lasts {plan.TotalDuration} which exceeds the cap of {request.Caps.MaxWorkout}.");
        }

        return plan;
    }

    private ImmutableArray<RoundPlan> Independent(WorkoutPlanRequest request, TransitionMatrix matrix)
    {
        var rounds = ImmutableArray.CreateBuilder<RoundPlan>(request.RoundCount);
        var missing = Coverable(request, matrix);
        for (var i = 0; i < request.RoundCount; i++)
        {
            var objective = request.RoundObjectives.IsEmpty ? request.Objective : request.RoundObjectives[i];
            rounds.Add(BuildRound(request, matrix, i, objective, request.Intensity, missing));
        }

        return rounds.ToImmutable();
    }

    private ImmutableArray<RoundPlan> Progression(WorkoutPlanRequest request, TransitionMatrix matrix)
    {
        var rounds = ImmutableArray.CreateBuilder<RoundPlan>(request.RoundCount);
        var missing = Coverable(request, matrix);
        for (var i = 0; i < request.RoundCount; i++)
        {
            var stage = StageOf(i, request.RoundCount);
            var objective = stage <= 3 ? WorkoutObjective.Technique : request.Objective;
            var intensity = Math.Clamp(request.Intensity + StageIntensityOffset[stage], RoundPlan.MinDifficulty, RoundPlan.MaxDifficulty);
            rounds.Add(BuildRound(request, matrix, i, objective, intensity, missing));
        }

        return rounds.ToImmutable();
    }

    private static int StageOf(int roundIndex, int roundCount) => roundCount switch
    {
        1 => 3,
        <= StageCount => (int)Math.Round(roundIndex * (StageCount - 1d) / (roundCount - 1), MidpointRounding.AwayFromZero),
        _ => (int)((long)roundIndex * StageCount / roundCount),
    };

    /// <summary>The requested families that have at least one move to call, so a family that has none never takes another one's place.</summary>
    private static List<TechniqueCategory> Coverable(WorkoutPlanRequest request, TransitionMatrix matrix) =>
        [.. request.CoveredCategories.Where(category => Callable(request, matrix, category).Count > 0)];

    /// <summary>The moves of a family a combination may be built around: allowed by the ruleset and level, not excluded and not changing the stance.</summary>
    private static List<TechniqueDefinition> Callable(WorkoutPlanRequest request, TransitionMatrix matrix, TechniqueCategory category) =>
        [.. matrix.Techniques.Where(t => t.Category == category && t.StanceEffect != StanceEffect.Changes && request.Emphasis.IsAllowed(t.Id))];

    /// <summary>
    /// Shares the families still missing among the rounds left, so they do not all crowd into the first one, and picks the move that stands for each of them.
    /// </summary>
    private static List<TechniqueDefinition> Preferred(WorkoutPlanRequest request, TransitionMatrix matrix, int roundIndex, List<TechniqueCategory> missing)
    {
        var share = (missing.Count + request.RoundCount - roundIndex - 1) / (request.RoundCount - roundIndex);
        var random = new GenerationRandom(request.Seed).Fork($"cover:{roundIndex}");
        var preferred = new List<TechniqueDefinition>(share);
        foreach (var category in missing.Take(share))
        {
            if (WeightedPicker.TryPick(random, [.. Callable(request, matrix, category).Where(t => !t.IsLateRoundsOnly || IsLateRound(roundIndex, request.RoundCount))],
                request.Emphasis.WeightPercent, out var technique))
            {
                preferred.Add(technique);
            }
        }

        return preferred;
    }

    private static RoundPlan BuildRound(
        WorkoutPlanRequest request, TransitionMatrix matrix, int roundIndex, WorkoutObjective objective, int intensity, List<TechniqueCategory> missing)
    {
        var rest = roundIndex == request.RoundCount - 1
            ? (request.IncludeCoolDown ? RestSchedulePolicy.TransitionRest : TimeSpan.Zero)
            : Min(RestSchedulePolicy.RestAfterRound(objective, intensity, request.Skill), request.Caps.MaxRest);
        var lateRound = IsLateRound(roundIndex, request.RoundCount);
        var options = new GenerationOptions(matrix, objective, intensity, request.Seed, request.Emphasis, request.TrainingMode, request.AllowConditioning, request.ComboLengthStep, lateRound);
        var preferred = missing.Count == 0 ? null : Preferred(request, matrix, roundIndex, missing);
        var round = new CalledRoundGenerator(options).Generate(
            $"r{roundIndex + 1}", request.RoundDuration, rest, firstOfSeveral: roundIndex == 0 && request.RoundCount > 1, preferred, firstRound: roundIndex == 0);
        var called = round.Drills.SelectMany(drill => drill.Techniques).Select(t => t.Category).ToHashSet();
        missing.RemoveAll(called.Contains);
        return round;
    }

    /// <summary>Whether the round is in the last third of the workout (rounded up), where the techniques kept for the end may be called.</summary>
    private static bool IsLateRound(int roundIndex, int roundCount) => roundIndex >= roundCount - (roundCount + 2) / 3;

    private static TimeSpan Min(TimeSpan a, TimeSpan b) => a < b ? a : b;
}
