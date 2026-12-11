using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;
using Ccw.Sports.BoxingTrainer.CompositionRoot;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Planning;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Planning;

[TestFixture]
public sealed class WorkoutPlanningServiceTests
{
    private static readonly WorkoutPlanningService Service = new(new WorkoutPlanner(), new WorkoutValidator());

    private static WorkoutBatchSpec Spec(IEnumerable<int>? rounds = null, IEnumerable<int>? seeds = null, TimeSpan? duration = null) =>
        new([SportRuleset.Boxing, SportRuleset.MuayThai], [SkillLevel.Beginner, SkillLevel.Advanced], [ProgressionStrategy.IndependentFocusRounds, ProgressionStrategy.TechnicalProgression],
            [WorkoutObjective.Technique, WorkoutObjective.SpeedAndPower], rounds ?? [3], seeds ?? [1, 2], duration ?? TimeSpan.FromMinutes(3), 6);

    [Test]
    public void PlanWorkout_ReturnsPlanReportAndScoreForTheSameWorkout()
    {
        var request = new WorkoutPlanRequest(CombatSport.Kickboxing, SkillLevel.Intermediate, WorkoutObjective.Technique, ProgressionStrategy.TechnicalProgression, 6, TimeSpan.FromMinutes(3), 6, 3, "k-1");
        var planned = Service.Handle(new PlanWorkoutQuery(request, "my-id"));

        Assert.That(planned.Plan.Id, Is.EqualTo("my-id"));
        Assert.That(planned.Report.IsValid, Is.True);
        Assert.That(planned.Score, Is.EqualTo(WorkoutQualityScorer.Score(planned.Plan, planned.Report)).Using<WorkoutQualityScore>((a, b) => a.Total == b.Total && a.Components.SequenceEqual(b.Components) ? 0 : 1));
        Assert.That(planned.Plan, Is.EqualTo(Service.Handle(new PlanWorkoutQuery(request, "my-id")).Plan));
    }

    [Test]
    public void PlanWorkout_PropagatesUnplannableRequests() =>
        Assert.Throws<DomainValidationException>(() => Service.Handle(new PlanWorkoutQuery(
            new WorkoutPlanRequest(CombatSport.Boxing, SkillLevel.Beginner, WorkoutObjective.Technique, ProgressionStrategy.IndependentFocusRounds, 3, TimeSpan.FromMinutes(3), 5, 1, "nope"))));

    [Test]
    public void Batch_ExportsEveryWorkoutWithStableNamesAndIndex()
    {
        var spec = Spec();
        var export = Service.Handle(new ExportWorkoutBatchQuery(spec));

        Assert.That(spec.Count, Is.EqualTo(2 * 2 * 2 * 2 * 1 * 2));
        Assert.That(export.Failures, Is.Empty);
        Assert.That(export.Items, Has.Length.EqualTo(spec.Count));
        Assert.That(export.Items.Select(i => i.Id).Distinct().Count(), Is.EqualTo(spec.Count));
        Assert.That(export.Items.Select(i => i.FileName), Is.All.Matches<string>(n => n.EndsWith(".json", StringComparison.Ordinal) && n == n.ToLowerInvariant()));
        Assert.That(export.Items.Select(i => i.Id), Is.EqualTo(spec.Expand().Select(e => e.Id)));
        Assert.That(export.Items.All(i => i.IsValid), Is.True);

        using var index = JsonDocument.Parse(export.IndexJson);
        Assert.That(index.RootElement.GetProperty("workouts").GetArrayLength(), Is.EqualTo(spec.Count));
        Assert.That(index.RootElement.GetProperty("failures").GetArrayLength(), Is.EqualTo(0));
    }

    [Test]
    public void Batch_IsByteIdenticalAcrossRuns()
    {
        var a = Service.Handle(new ExportWorkoutBatchQuery(Spec()));
        var b = new WorkoutPlanningService(new WorkoutPlanner(), new WorkoutValidator()).Handle(new ExportWorkoutBatchQuery(Spec()));

        Assert.That(a.IndexJson, Is.EqualTo(b.IndexJson));
        Assert.That(a.Items.Select(i => i.Json), Is.EqualTo(b.Items.Select(i => i.Json)));
    }

    [Test]
    public void Batch_CollectsUnplannableWorkoutsAsFailuresInsteadOfAborting()
    {
        // 20 rounds of 5 minutes exceed the 90 minute cap; 2 rounds are fine.
        var spec = new WorkoutBatchSpec([SportRuleset.Boxing], [SkillLevel.Intermediate], [ProgressionStrategy.IndependentFocusRounds], [WorkoutObjective.Technique], [2, 20], [1], TimeSpan.FromMinutes(5), 5);
        var export = Service.Handle(new ExportWorkoutBatchQuery(spec));

        Assert.That(export.Items, Has.Length.EqualTo(1));
        Assert.That(export.Failures, Has.Length.EqualTo(1));
        Assert.That(export.Failures[0].Id, Does.Contain("-r20-"));
        Assert.That(export.Failures[0].Message, Does.Contain("exceeds the cap"));
        using var index = JsonDocument.Parse(export.IndexJson);
        Assert.That(index.RootElement.GetProperty("failures").GetArrayLength(), Is.EqualTo(1));
    }

    [Test]
    public void Batch_CanBeCancelled()
    {
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        Assert.Throws<OperationCanceledException>(() => Service.Handle(new ExportWorkoutBatchQuery(Spec()), cancelled.Token));
    }

    [Test]
    public void ReviewDocument_ContainsRequestPlanValidationQualityAndQuestions()
    {
        var export = Service.Handle(new ExportWorkoutBatchQuery(Spec(seeds: [4])));
        var item = export.Items.First(i => i.Id.Contains("technicalprogression", StringComparison.Ordinal));
        using var document = JsonDocument.Parse(item.Json);
        var root = document.RootElement;

        Assert.That(root.GetProperty("schemaVersion").GetInt32(), Is.EqualTo(1));
        Assert.That(root.GetProperty("kind").GetString(), Is.EqualTo("workoutReview"));
        Assert.That(root.GetProperty("request").GetProperty("strategy").GetString(), Is.EqualTo("technicalProgression"));
        Assert.That(root.GetProperty("request").GetProperty("seed").GetInt32(), Is.EqualTo(4));
        Assert.That(root.GetProperty("validation").GetProperty("isValid").GetBoolean(), Is.True);
        Assert.That(root.GetProperty("quality").GetProperty("total").GetDouble(), Is.EqualTo(item.Total));
        Assert.That(root.GetProperty("quality").GetProperty("components").GetArrayLength(), Is.EqualTo(7));
        Assert.That(root.GetProperty("quality").GetProperty("metrics").GetProperty("roundCount").GetInt32(), Is.EqualTo(3));
        Assert.That(root.GetProperty("reviewQuestions").GetArrayLength(), Is.EqualTo(PureWorkoutReviewJson.ReviewQuestions.Count));
        Assert.That(item.Json, Does.Not.Contain("\r"));
    }

    [Test]
    public void ReviewDocument_PlanSectionRoundTripsThroughThePlanReader()
    {
        var request = new WorkoutPlanRequest(CombatSport.MuayThai, SkillLevel.Advanced, WorkoutObjective.SpeedAndPower, ProgressionStrategy.TechnicalProgression, 4, TimeSpan.FromMinutes(3), 7, 9);
        var planned = Service.Handle(new PlanWorkoutQuery(request));
        var json = PureWorkoutReviewJson.Serialize(planned.Plan, planned.Report, planned.Score, request);

        using var document = JsonDocument.Parse(json);
        var wrapped = $"{{\"schemaVersion\":1,\"workout\":{document.RootElement.GetProperty("plan").GetRawText()}}}";
        Assert.That(PureWorkoutPlanJson.Deserialize(wrapped), Is.EqualTo(planned.Plan));
    }

    [Test]
    public void ReviewDocument_ListsValidationIssues()
    {
        var kick = TechniqueCatalog.Default.All.First(t => t.Category == TechniqueCategory.Kick);
        var drill = new DrillPlan("d1", WorkoutObjective.Technique, DrillExecutionMode.ContinuousSequence, [TechniqueCatalog.Default.Get("jab").ToCall(), kick.ToCall()], TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(2));
        var plan = new WorkoutPlan("bad", CombatSport.Boxing, "standard", WorkoutObjective.Technique, SkillLevel.Intermediate, TrainingMode.HeavyBag, 5,
            [new RoundPlan("r1", WorkoutObjective.Technique, TimeSpan.FromMinutes(1), [drill], 5, TimeSpan.Zero)]);
        var report = new WorkoutValidator().Validate(plan);
        var json = PureWorkoutReviewJson.Serialize(plan, report, WorkoutQualityScorer.Score(plan, report));

        using var document = JsonDocument.Parse(json);
        var issues = document.RootElement.GetProperty("validation").GetProperty("issues");
        Assert.That(issues[0].GetProperty("code").GetString(), Is.EqualTo("techniqueNotLegalForRuleset"));
        Assert.That(issues[0].GetProperty("severity").GetString(), Is.EqualTo("error"));
        Assert.That(document.RootElement.TryGetProperty("request", out _), Is.False);
    }

    [Test]
    public void CompositionRoot_ResolvesThePlanningServiceWithoutAnyPorts()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IWorkoutHistoryPort>());
        services.AddSingleton(Substitute.For<IWorkoutCheckpointPort>());
        services.AddAppServices();
        using var provider = services.BuildServiceProvider();

        Assert.That(provider.GetRequiredService<WorkoutPlanningService>(), Is.SameAs(provider.GetRequiredService<WorkoutPlanningService>()));
    }

    [Test]
    public void BatchSpec_IdsAreAlwaysSafeLeafFileNames()
    {
        var hostile = new SportRuleset(CombatSport.Boxing, "../../etc/pass wd", [TechniqueCategory.Punch], allowsLowKicks: false);
        var spec = new WorkoutBatchSpec([hostile], [SkillLevel.Beginner], [ProgressionStrategy.IndependentFocusRounds], [WorkoutObjective.Technique], [3], [1], TimeSpan.FromMinutes(3), 5);

        foreach (var (id, _) in spec.Expand())
        {
            Assert.That(id, Does.Match("^[a-z0-9-]+$"));
        }

        var export = Service.Handle(new ExportWorkoutBatchQuery(spec));
        Assert.That(export.Items, Is.Empty);
        Assert.That(export.Failures[0].Id, Does.Match("^[a-z0-9-]+$"));
    }

    [Test]
    public void BatchSpec_ValidatesDimensionsAndSize()
    {
        Assert.Throws<DomainValidationException>(() => new WorkoutBatchSpec([], [SkillLevel.Beginner], [ProgressionStrategy.IndependentFocusRounds], [WorkoutObjective.Technique], [3], [1], TimeSpan.FromMinutes(3), 5));
        Assert.Throws<DomainValidationException>(() => Spec(rounds: [3], seeds: Enumerable.Range(1, 400), duration: TimeSpan.FromMinutes(3)));
        Assert.Throws<DomainValidationException>(() => Spec(rounds: [30]));
        Assert.Throws<DomainValidationException>(() => Spec(duration: TimeSpan.FromSeconds(5)));
        Assert.That(Spec(rounds: [3, 3, 4], seeds: [1, 1]).Count, Is.EqualTo(2 * 2 * 2 * 2 * 2 * 1));
    }
}
