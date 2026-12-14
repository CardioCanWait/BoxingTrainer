using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Planning;

[TestFixture]
public sealed class WorkoutValidationTests
{
    private static readonly TechniqueCatalog Catalog = TechniqueCatalog.Default;
    private static readonly WorkoutValidator Validator = new();
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    private static TechniqueCall Call(string id) => Catalog.Get(id).ToCall();

    private static DrillPlan Drill(string id, string[] techniques, TimeSpan? duration = null, TimeSpan? interval = null, DrillExecutionMode mode = DrillExecutionMode.ContinuousSequence, TimeSpan? repeat = null, bool finisher = false) =>
        new(id, WorkoutObjective.Technique, mode, techniques.Select(Call), duration ?? Minute, interval ?? TimeSpan.FromSeconds(2), repeat, finisher);

    private static RoundPlan Round(string id, IEnumerable<DrillPlan> drills, TimeSpan? duration = null, TimeSpan? rest = null, int difficulty = 5, IntervalSchedule? intervals = null) =>
        new(id, WorkoutObjective.Technique, duration ?? Minute, drills, difficulty, rest ?? TimeSpan.Zero, intervals);

    private static WorkoutPlan Plan(IEnumerable<RoundPlan> rounds, CombatSport sport = CombatSport.Boxing, string ruleset = "standard", SkillLevel skill = SkillLevel.Intermediate, RoundPlan? warmUp = null, RoundPlan? coolDown = null) =>
        new("w", sport, ruleset, WorkoutObjective.Technique, skill, TrainingMode.HeavyBag, 5, rounds, warmUp, coolDown);

    private static WorkoutPlan Good() => Plan([Round("r1", [Drill("d1", ["jab", "cross"])])]);

    private static IEnumerable<WorkoutIssueCode> Codes(WorkoutPlan plan, WorkoutValidator? validator = null) =>
        (validator ?? Validator).Validate(plan).Issues.Select(i => i.Code);

    [Test]
    public void ValidWorkout_HasNoIssues()
    {
        var report = Validator.Validate(Good());
        Assert.That(report.Issues, Is.Empty);
        Assert.That(report.IsValid, Is.True);
    }

    [Test]
    public void DurationCaps_AreChecked()
    {
        var tiny = new WorkoutDurationCaps(TimeSpan.FromSeconds(90), TimeSpan.FromSeconds(100), 1, Minute, Minute, TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(5));
        var validator = new WorkoutValidator(caps: tiny);
        var longWarmUp = Round("warm", [Drill("wd", ["jab", "cross"], TimeSpan.FromMinutes(2))], TimeSpan.FromMinutes(2));
        var longCoolDown = Round("cool", [Drill("cd", ["jab", "cross"], TimeSpan.FromMinutes(2))], TimeSpan.FromMinutes(2));
        var plan = Plan(
            [Round("r1", [Drill("d1", ["jab", "cross"])], Minute, TimeSpan.FromSeconds(30)), Round("r2", [Drill("d2", ["jab", "cross"], TimeSpan.FromSeconds(150))], TimeSpan.FromSeconds(150))],
            warmUp: longWarmUp,
            coolDown: longCoolDown);

        var codes = Codes(plan, validator).ToList();

        Assert.That(codes, Is.SupersetOf(new[]
        {
            WorkoutIssueCode.RoundTooShort, WorkoutIssueCode.RoundTooLong, WorkoutIssueCode.TooManyRounds, WorkoutIssueCode.WarmUpTooLong,
            WorkoutIssueCode.CoolDownTooLong, WorkoutIssueCode.RestTooLong, WorkoutIssueCode.WorkoutTooLong,
        }));
    }

    [Test]
    public void TimingConsistency_IsChecked()
    {
        var plan = Plan(
        [
            Round("r1", [Drill("d1", ["jab", "cross", "jab", "cross"], TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(5))], TimeSpan.FromSeconds(10)),
            Round("r2", [Drill("d2", ["jab", "cross"], Minute, TimeSpan.FromSeconds(2), DrillExecutionMode.CoachPacedRepetition, TimeSpan.FromSeconds(3))]),
            Round("r3", [Drill("d3", ["jab", "cross"], TimeSpan.FromSeconds(10)), Drill("d4", ["jab", "cross"], TimeSpan.FromSeconds(10), finisher: true), Drill("d5", ["cross", "jab"], TimeSpan.FromSeconds(10))], Minute, Minute),
        ]);

        var codes = Codes(plan).ToList();

        Assert.That(codes, Is.SupersetOf(new[]
        {
            WorkoutIssueCode.PassDoesNotFitDrill, WorkoutIssueCode.RepeatShorterThanPass, WorkoutIssueCode.FinisherNotLast,
            WorkoutIssueCode.IdleRoundTime, WorkoutIssueCode.TrailingRest,
        }));
    }

    [Test]
    public void IntervalRound_MustMatchItsWorkDrill()
    {
        var mismatched = Round("r1", [Drill("d1", ["jab", "cross"], TimeSpan.FromSeconds(20), mode: DrillExecutionMode.Conditioning)], Minute, intervals: new IntervalSchedule(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(10), 1));
        Assert.That(Codes(Plan([mismatched])), Does.Contain(WorkoutIssueCode.IntervalWorkMismatch));

        var matching = Round("r1", [Drill("d1", ["jab", "cross"], TimeSpan.FromSeconds(30), mode: DrillExecutionMode.Conditioning)], Minute, intervals: new IntervalSchedule(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(10), 1));
        Assert.That(Codes(Plan([matching])), Does.Not.Contain(WorkoutIssueCode.IntervalWorkMismatch));
    }

    [Test]
    public void EasyBlocks_AreFlaggedWhenTooHard()
    {
        var hardWarmUp = Round("warm", [Drill("wd", ["jab", "cross"])], difficulty: 8);
        Assert.That(Codes(Plan([Good().Rounds[0]], warmUp: hardWarmUp)), Does.Contain(WorkoutIssueCode.EasyBlockTooHard));
    }

    [Test]
    public void IllegalMovements_AreReported()
    {
        var boxing = SportRuleset.Boxing;
        var boxingMatrix = TransitionMatrix.Create(Catalog, boxing, SkillLevel.Beginner);
        var kick = Catalog.All.First(t => t.Category == TechniqueCategory.Kick);
        Assert.That(boxing.IsLegal(kick), Is.False);
        var intermediateTechnique = Catalog.All.First(t => boxing.IsLegal(t) && t.MinimumSkill == SkillLevel.Intermediate);
        var pair = boxingMatrix.Techniques.SelectMany(a => boxingMatrix.Techniques.Select(b => (A: a, B: b))).First(p => !boxingMatrix.IsValid(p.A.Id, p.B.Id));

        var plan = Plan(
        [
            Round("r1", [Drill("d1", ["jab", kick.Id])]),
            Round("r2", [Drill("d2", ["jab", intermediateTechnique.Id])]),
            Round("r3", [Drill("d3", [pair.A.Id, pair.B.Id])]),
            Round("r4", [new DrillPlan("d4", WorkoutObjective.Technique, DrillExecutionMode.ContinuousSequence, [new TechniqueCall("flying-dragon", TechniqueCategory.Kick)], Minute, TimeSpan.FromSeconds(2))]),
            Round("r5", [new DrillPlan("d5", WorkoutObjective.Technique, DrillExecutionMode.ContinuousSequence, [new TechniqueCall("jab", TechniqueCategory.Kick)], Minute, TimeSpan.FromSeconds(2))]),
        ]);

        var issues = Validator.Validate(Plan(plan.Rounds, skill: SkillLevel.Beginner)).Issues;

        Assert.That(issues.Select(i => i.Code), Is.SupersetOf(new[]
        {
            WorkoutIssueCode.TechniqueNotLegalForRuleset, WorkoutIssueCode.TechniqueAboveSkillLevel, WorkoutIssueCode.InvalidTransition,
            WorkoutIssueCode.UnknownTechnique, WorkoutIssueCode.CategoryMismatch,
        }));
        Assert.That(issues.Where(i => i.Code == WorkoutIssueCode.TechniqueNotLegalForRuleset).Select(i => i.Location), Has.Some.Contain("round r1 / drill d1"));
        Assert.That(issues.All(i => i.Severity == WorkoutIssueSeverity.Error), Is.True);
    }

    [Test]
    public void UnknownRuleset_IsReported() =>
        Assert.That(Codes(Plan([Round("r1", [Drill("d1", ["jab", "cross"])])], ruleset: "nope")), Is.EqualTo(new[] { WorkoutIssueCode.UnknownRuleset }));

    [Test]
    public void RepeatedDrills_MustLoop()
    {
        var matrix = TransitionMatrix.Create(Catalog, SportRuleset.MuayThai, SkillLevel.Advanced);
        var bad = matrix.Techniques.SelectMany(a => matrix.Techniques.Select(b => (A: a, B: b))).First(p => matrix.IsValid(p.A.Id, p.B.Id) && !matrix.IsValid(p.B.Id, p.A.Id));
        var drill = Drill("d1", [bad.A.Id, bad.B.Id], mode: DrillExecutionMode.CoachPacedRepetition, repeat: TimeSpan.FromSeconds(6));
        Assert.That(Codes(Plan([Round("r1", [drill])], CombatSport.MuayThai, "standard", SkillLevel.Advanced)), Does.Contain(WorkoutIssueCode.InvalidLoopTransition));
    }

    [Test]
    public void ReportOrderIsStable() =>
        Assert.That(Validator.Validate(Plan([Round("r1", [Drill("d1", ["jab", "cross", "jab"], TimeSpan.FromSeconds(4))], Minute, Minute)])).Issues.Select(i => i.Code),
            Is.EqualTo(Validator.Validate(Plan([Round("r1", [Drill("d1", ["jab", "cross", "jab"], TimeSpan.FromSeconds(4))], Minute, Minute)])).Issues.Select(i => i.Code)));

    public static IEnumerable<TestCaseData> PlannedScenarios()
    {
        foreach (var ruleset in SportRuleset.All)
        {
            foreach (var skill in Enum.GetValues<SkillLevel>())
            {
                foreach (var strategy in Enum.GetValues<ProgressionStrategy>())
                {
                    yield return new TestCaseData(ruleset, skill, strategy).SetName($"{ruleset}@{skill}/{strategy}");
                }
            }
        }
    }

    [TestCaseSource(nameof(PlannedScenarios))]
    public void PlannedWorkouts_PassTheValidatorWithoutErrorsAndScoreWell(SportRuleset ruleset, SkillLevel skill, ProgressionStrategy strategy)
    {
        var planner = new WorkoutPlanner();
        foreach (var objective in Enum.GetValues<WorkoutObjective>())
        {
            foreach (var rounds in new[] { 1, 3, 6 })
            {
                var plan = planner.Plan(new WorkoutPlanRequest(ruleset.Sport, skill, objective, strategy, rounds, TimeSpan.FromMinutes(3), 6, 21, ruleset.Id));
                var report = Validator.Validate(plan);
                Assert.That(report.Issues.Where(i => i.Severity == WorkoutIssueSeverity.Error), Is.Empty, $"{objective}/{rounds}: {string.Join("; ", report.Issues.Select(i => i.Message))}");
                var score = WorkoutQualityScorer.Score(plan, report);
                Assert.That(score.Total, Is.GreaterThanOrEqualTo(50d), $"{objective}/{rounds}: {string.Join("; ", score.Components.Select(c => $"{c.Name}={c.Score}"))}");
            }
        }
    }

    [Test]
    public void Score_IsDeterministicBoundedAndWeightedTo100()
    {
        var plan = new WorkoutPlanner().Plan(new WorkoutPlanRequest(CombatSport.Boxing, SkillLevel.Intermediate, WorkoutObjective.Technique, ProgressionStrategy.TechnicalProgression, 6, TimeSpan.FromMinutes(3), 6, 5));
        var report = Validator.Validate(plan);
        var a = WorkoutQualityScorer.Score(plan, report);
        var b = WorkoutQualityScorer.Score(plan, report);

        Assert.That(a.Total, Is.EqualTo(b.Total));
        Assert.That(a.Components, Is.EqualTo(b.Components));
        Assert.That(a.Total, Is.InRange(0d, 100d));
        Assert.That(a.Components.Sum(c => c.Weight), Is.EqualTo(100));
        Assert.That(a.Components.Select(c => c.Name), Is.EqualTo(new[] { "validity", "safety", "variety", "balance", "progression", "work-rest", "timing" }));
        Assert.That(a.Components.All(c => c.Score is >= 0 and <= 100), Is.True);
    }

    [Test]
    public void Score_ProgressionBeatsNoProgression_AndErrorsCapTheTotal()
    {
        var planner = new WorkoutPlanner();
        var progression = planner.Plan(new WorkoutPlanRequest(CombatSport.Boxing, SkillLevel.Intermediate, WorkoutObjective.Technique, ProgressionStrategy.TechnicalProgression, 6, TimeSpan.FromMinutes(3), 6, 5));
        var progressionScore = WorkoutQualityScorer.Score(progression, Validator.Validate(progression)).Components.Single(c => c.Name == "progression").Score;
        Assert.That(progressionScore, Is.GreaterThan(80d));

        var broken = Plan([Round("r1", [Drill("d1", ["jab", Catalog.All.First(t => t.Category == TechniqueCategory.Kick).Id])])]);
        var report = Validator.Validate(broken);
        Assert.That(report.IsValid, Is.False);
        Assert.That(WorkoutQualityScorer.Score(broken, report).Total, Is.LessThanOrEqualTo(WorkoutQualityScorer.ErrorCeiling));
    }

    [Test]
    public void Score_SeparatesMovementSafetyFromGeneralValidity()
    {
        var kick = Catalog.All.First(t => t.Category == TechniqueCategory.Kick).Id;
        var illegal = Plan([Round("r1", [Drill("d1", ["jab", kick])])]);
        var illegalScore = WorkoutQualityScorer.Score(illegal, Validator.Validate(illegal));
        Assert.That(illegalScore.Components.Single(c => c.Name == "safety").Score, Is.LessThan(100d));
        Assert.That(illegalScore.Components.Single(c => c.Name == "validity").Score, Is.EqualTo(100d));

        var idle = Plan([Round("r1", [Drill("d1", ["jab", "cross"], TimeSpan.FromSeconds(20))], Minute)]);
        var idleScore = WorkoutQualityScorer.Score(idle, Validator.Validate(idle));
        Assert.That(idleScore.Components.Single(c => c.Name == "safety").Score, Is.EqualTo(100d));
        Assert.That(idleScore.Components.Single(c => c.Name == "validity").Score, Is.LessThan(100d));
    }

    [Test]
    public void Score_PunishesDominantTechniqueAndOffScheduleRest()
    {
        var dominant = Plan([Round("r1", [Drill("d1", ["jab", "cross", "jab", "cross", "jab", "jab"])]), Round("r2", [Drill("d2", ["jab", "cross", "jab", "jab"])])]);
        var score = WorkoutQualityScorer.Score(dominant, Validator.Validate(dominant));
        Assert.That(score.Components.Single(c => c.Name == "balance").Score, Is.LessThan(100d));
        Assert.That(score.Components.Single(c => c.Name == "work-rest").Score, Is.LessThan(100d), "no rest where the schedule asks for some");
    }

    [Test]
    public void Metrics_MeasureTheWorkout()
    {
        var plan = Plan([Round("r1", [Drill("d1", ["jab", "cross"], TimeSpan.FromSeconds(45))], rest: TimeSpan.FromSeconds(30)), Round("r2", [Drill("d2", ["jab", "lead-hook"], TimeSpan.FromSeconds(60), finisher: true)])]);
        var metrics = WorkoutMetrics.From(plan);

        Assert.That(metrics.RoundCount, Is.EqualTo(2));
        Assert.That(metrics.DrillCount, Is.EqualTo(2));
        Assert.That(metrics.TechniqueCallCount, Is.EqualTo(4));
        Assert.That(metrics.DistinctTechniqueCount, Is.EqualTo(3));
        Assert.That(metrics.MaxTechniqueShare, Is.EqualTo(0.5));
        Assert.That(metrics.WorkDuration, Is.EqualTo(TimeSpan.FromSeconds(105)));
        Assert.That(metrics.IdleDuration, Is.EqualTo(TimeSpan.FromSeconds(15)));
        Assert.That(metrics.RestDuration, Is.EqualTo(TimeSpan.FromSeconds(30)));
        Assert.That(metrics.TotalDuration, Is.EqualTo(plan.TotalDuration));
        Assert.That(metrics.FinisherCount, Is.EqualTo(1));
        Assert.That(metrics.CategoryCounts["Punch"], Is.EqualTo(4));
        Assert.That(metrics.MeanRoundDifficulty, Is.EqualTo(5d));
    }
}
