using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Catalog;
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
    public void Templates_HaveUniqueIdsAndEveryGroupHasOne()
    {
        Assert.That(PureWorkoutTemplateCatalog.All.Select(t => t.Id), Is.Unique);
        Assert.That(PureWorkoutTemplateCatalog.All.Length, Is.EqualTo(Enum.GetValues<WorkoutObjective>().Length));
        Assert.That(PureWorkoutTemplateCatalog.Groups.Select(group => group.Key), Is.EqualTo(WorkoutFocusCatalog.All));
        Assert.That(PureWorkoutTemplateCatalog.All.Select(template => template.Objective), Is.EquivalentTo(Enum.GetValues<WorkoutObjective>()));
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

        var plan = new WorkoutPlanner().Plan(PureWorkoutTemplateCatalog.ToRequest(template, preferences, 7), PureWorkoutTemplateCatalog.PlanId(template, preferences, 7));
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

        var request = PureWorkoutTemplateCatalog.ToRequest(template, preferences, 1);

        Assert.That(request.Emphasis.IsAllowed("lead-hook"), Is.False);
    }
}
