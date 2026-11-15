using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Validation;

/// <summary>
/// Scores a workout from 0 to 100 using only deterministic structural measurements, never anything the app cannot observe. Seven weighted components:
/// <c>validity</c> (20; duration-cap and timing findings of the <see cref="WorkoutValidationReport"/>), <c>safety</c> (10; movement-legality findings and
/// warm-ups or cooldowns that are too hard), <c>variety</c> (15; distinct techniques against what the skill level
/// can use), <c>balance</c> (15; no single technique dominating), <c>progression</c> (15; difficulty not falling and earlier techniques revisited),
/// <c>work-rest</c> (15; rests close to <see cref="RestSchedulePolicy"/> for the round) and <c>timing</c> (10; little idle time inside rounds). A workout with
/// validation errors can never score above 49. The score supports ranking and LLM-assisted review; it is not a claim about physiological benefit.
/// </summary>
public static class WorkoutQualityScorer
{
    /// <summary>Highest total a workout with validation errors can receive.</summary>
    public const double ErrorCeiling = 49d;

    private const double RestToleranceSeconds = 15d;
    private const double RestWorstSeconds = 60d;

    /// <summary>Scores a workout; <paramref name="report"/> must be the validation report of the same workout.</summary>
    public static WorkoutQualityScore Score(WorkoutPlan plan, WorkoutValidationReport report)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(report);
        var metrics = WorkoutMetrics.From(plan);
        ImmutableArray<QualityComponent> components =
        [
            Validity(report),
            Safety(report),
            Variety(plan, metrics),
            Balance(metrics),
            Progression(plan),
            WorkRest(plan),
            Timing(metrics),
        ];

        var total = components.Sum(c => c.Score * c.Weight) / components.Sum(c => c.Weight);
        if (!report.IsValid)
        {
            total = Math.Min(total, ErrorCeiling);
        }

        return new WorkoutQualityScore(Round(total), components, metrics);
    }

    private static bool IsSafetyIssue(WorkoutValidationIssue issue) =>
        issue.Code >= WorkoutIssueCode.UnknownRuleset || issue.Code == WorkoutIssueCode.EasyBlockTooHard;

    private static QualityComponent Validity(WorkoutValidationReport report) =>
        Penalised("validity", 20, report.Issues.Where(i => !IsSafetyIssue(i)).ToList(), "cap and timing");

    private static QualityComponent Safety(WorkoutValidationReport report) =>
        Penalised("safety", 10, report.Issues.Where(IsSafetyIssue).ToList(), "movement legality and easy-block");

    private static QualityComponent Penalised(string name, int weight, IReadOnlyList<WorkoutValidationIssue> issues, string what)
    {
        var errors = issues.Count(i => i.Severity == WorkoutIssueSeverity.Error);
        var warnings = issues.Count - errors;
        return new(name, Round(Math.Clamp(100d - (40d * errors) - (5d * warnings), 0d, 100d)), weight, $"{errors} {what} error(s), {warnings} warning(s).");
    }

    private static QualityComponent Variety(WorkoutPlan plan, WorkoutMetrics metrics)
    {
        var target = plan.SkillLevel switch
        {
            SkillLevel.Beginner => 5,
            SkillLevel.Intermediate => 9,
            _ => 12,
        };

        var score = 100d * Math.Min(1d, metrics.DistinctTechniqueCount / (double)target);
        return new("variety", Round(score), 15, $"{metrics.DistinctTechniqueCount} distinct technique(s) in the training rounds; {target} expected for {plan.SkillLevel}.");
    }

    private static QualityComponent Balance(WorkoutMetrics metrics)
    {
        const double comfortable = 0.30d;
        var score = metrics.MaxTechniqueShare <= comfortable ? 100d : Math.Max(0d, 100d - ((metrics.MaxTechniqueShare - comfortable) * 200d));
        return new("balance", Round(score), 15, $"The most used technique makes up {metrics.MaxTechniqueShare:P0} of the calls (comfortable up to {comfortable:P0}).");
    }

    private static QualityComponent Progression(WorkoutPlan plan)
    {
        if (plan.Rounds.Length < 2)
        {
            return new("progression", 100d, 15, "A single round has no progression to assess.");
        }

        var pairs = plan.Rounds.Length - 1;
        var nonDecreasing = Enumerable.Range(1, pairs).Count(i => plan.Rounds[i].RelativeDifficulty >= plan.Rounds[i - 1].RelativeDifficulty);
        var seen = new HashSet<string>(plan.Rounds[0].Drills.SelectMany(d => d.Techniques).Select(t => t.TechniqueId), StringComparer.Ordinal);
        var revisited = 0;
        for (var i = 1; i < plan.Rounds.Length; i++)
        {
            var ids = plan.Rounds[i].Drills.SelectMany(d => d.Techniques).Select(t => t.TechniqueId).ToList();
            revisited += ids.Any(seen.Contains) ? 1 : 0;
            seen.UnionWith(ids);
        }

        var score = 50d * nonDecreasing / pairs + 50d * revisited / pairs;
        return new("progression", Round(score), 15, $"Difficulty does not fall in {nonDecreasing}/{pairs} round transitions; {revisited}/{pairs} rounds revisit earlier techniques.");
    }

    private static QualityComponent WorkRest(WorkoutPlan plan)
    {
        var restRounds = plan.Rounds.Take(plan.Rounds.Length - 1).ToList();
        if (restRounds.Count == 0)
        {
            return new("work-rest", 100d, 15, "A single round has no rest to assess.");
        }

        var scores = restRounds.Select(round =>
        {
            var expected = RestSchedulePolicy.RestAfterRound(round.Focus, round.RelativeDifficulty, plan.SkillLevel);
            var deviation = Math.Abs((round.RestAfter - expected).TotalSeconds);
            return deviation <= RestToleranceSeconds ? 100d : Math.Max(0d, 100d * (1d - ((deviation - RestToleranceSeconds) / (RestWorstSeconds - RestToleranceSeconds))));
        }).ToList();

        return new("work-rest", Round(scores.Average()), 15, $"Rest after {restRounds.Count} round(s) compared with the objective, intensity and skill schedule (tolerance {RestToleranceSeconds:0} s).");
    }

    private static QualityComponent Timing(WorkoutMetrics metrics)
    {
        var blockTime = metrics.WorkDuration + metrics.IdleDuration;
        var idleShare = blockTime <= TimeSpan.Zero ? 0d : metrics.IdleDuration / blockTime;
        return new("timing", Round(Math.Max(0d, 100d - (idleShare * 500d))), 10, $"{metrics.IdleDuration} idle inside blocks ({idleShare:P1} of block time).");
    }

    private static double Round(double value) => Math.Round(value, 1, MidpointRounding.AwayFromZero);
}
