using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Catalog;

/// <summary>The built-in template catalog must be well formed and every template must plan into a valid workout for every sport and equipment mode.</summary>
[TestFixture]
public sealed class PureWorkoutTemplateCatalogTests
{
    private static IEnumerable<TestCaseData> TemplatesBySportAndMode() =>
        from template in PureWorkoutTemplateCatalog.All
        from sport in Enum.GetValues<CombatSport>()
        from mode in Enum.GetValues<TrainingMode>()
        select new TestCaseData(template.Id, sport, mode).SetName($"Plan_{template.Id}_{sport}_{mode}_IsValid");

    [Test]
    public void Templates_HaveUniqueIdsAndCoverEveryFocusInCanonicalOrder()
    {
        Assert.That(PureWorkoutTemplateCatalog.All.Select(t => t.Id), Is.Unique);
        Assert.That(PureWorkoutTemplateCatalog.All.Length, Is.EqualTo(Enum.GetValues<WorkoutObjective>().Length));
        Assert.That(PureWorkoutTemplateCatalog.All.Select(template => template.Objective), Is.EqualTo(WorkoutFocusCatalog.All));
    }

    [Test]
    public void Find_ReturnsTemplateByIdAndNullForUnknown()
    {
        Assert.That(PureWorkoutTemplateCatalog.Find("technique-basics"), Is.Not.Null);
        Assert.That(PureWorkoutTemplateCatalog.Find("nope"), Is.Null);
        Assert.That(PureWorkoutTemplateCatalog.Find(null), Is.Null);
    }

    [TestCaseSource(nameof(TemplatesBySportAndMode))]
    public void Plan_EveryTemplateOnEverySportAndMode_IsValid(string templateId, CombatSport sport, TrainingMode mode)
    {
        var template = PureWorkoutTemplateCatalog.Find(templateId)!;
        var preferences = new UserPreferences([sport], mode);

        var plan = new WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(PureWorkoutTemplateCatalog.ToOptions(template, preferences), 7), PureWorkoutTemplateCatalog.PlanId(template, preferences, 7));
        var report = new WorkoutValidator().Validate(plan);

        Assert.That(report.IsValid, Is.True, string.Join("; ", report.Issues.Select(i => i.ToString())));
        Assert.That(plan.TrainingMode, Is.EqualTo(mode));
        Assert.That(plan.Sport, Is.EqualTo(sport));
        Assert.That(plan.Rounds, Is.Not.Empty);
    }

    [Test]
    public void ToRequest_CarriesExcludedTechniquesFromPreferences()
    {
        var template = PureWorkoutTemplateCatalog.Find("technique-basics")!;
        var preferences = new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag, excludedTechniqueIds: ["lead-hook"]);

        var request = PureCustomWorkoutRequest.ToRequest(PureWorkoutTemplateCatalog.ToOptions(template, preferences), 1);

        Assert.That(request.Emphasis.IsAllowed("lead-hook"), Is.False);
    }

    [TestCase("power-rounds", WorkoutObjective.SpeedAndPower, 5, 120, 7)]
    [TestCase("aerobic-base", WorkoutObjective.AerobicConditioning, 4, 240, 5)]
    [TestCase("interval-burner", WorkoutObjective.HighIntensityIntervalTraining, 8, 30, 8)]
    [TestCase("technique-basics", WorkoutObjective.Technique, 4, 180, 4)]
    public void Plan_UsesTheRoundShapeAndIntensityDefinedForItsFocus(
        string templateId, WorkoutObjective objective, int rounds, int seconds, int intensity)
    {
        var template = PureWorkoutTemplateCatalog.Find(templateId)!;
        var preferences = new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag);

        var plan = new WorkoutPlanner().Plan(
            PureCustomWorkoutRequest.ToRequest(PureWorkoutTemplateCatalog.ToOptions(template, preferences), 17),
            PureWorkoutTemplateCatalog.PlanId(template, preferences, 17));

        Assert.That(plan.Objective, Is.EqualTo(objective));
        Assert.That(plan.Rounds.Length, Is.EqualTo(rounds));
        Assert.That(plan.Rounds.Select(round => round.Duration), Is.All.EqualTo(TimeSpan.FromSeconds(seconds)));
        Assert.That(plan.Intensity, Is.EqualTo(intensity));
        Assert.That(plan.Rounds.Take(rounds - 1).Select(round => round.RestAfter),
            Is.All.EqualTo(RestSchedulePolicy.RestAfterRound(objective, intensity, SkillLevel.Intermediate)));
    }
}
