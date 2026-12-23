using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Customization;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>
/// A workout's length is stated as the workout itself (rounds and the rests between them) with the warm-up and the cool-down, each with its transition rest,
/// listed separately.
/// </summary>
[TestFixture]
public sealed class WorkoutLengthBreakdownTests
{
    private readonly WorkoutTexts _texts = new();

    [SetUp]
    public void SetUp() => AppResources.Culture = CultureInfo.GetCultureInfo("en");

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    private static RoundPlan[] Rounds() => [Round("r1", 180, 60), Round("r2", 180, 45)];

    // Authored, so the warm-up and cool-down stay as written.
    private static WorkoutPlan Plan(bool warmUp = true, bool coolDown = true) => Workout(
        Rounds(),
        warmUp ? Round("w", 120, 30) : null,
        coolDown ? Round("c", 90, 0) : null,
        WorkoutPlan.AuthoredGeneratorVersion);

    [TestCase(true, true, 150, 135)]
    [TestCase(false, true, 0, 135)]
    [TestCase(true, false, 150, 0)]
    [TestCase(false, false, 0, 0)]
    public void Split_GivesEachPartItsOwnTransitionRest(bool warmUp, bool coolDown, int warmUpSeconds, int coolDownSeconds)
    {
        var plan = Plan(warmUp, coolDown);

        var expected = new WorkoutTimeSplit(TimeSpan.FromSeconds(warmUpSeconds), TimeSpan.FromSeconds(420), TimeSpan.FromSeconds(coolDownSeconds));
        Assert.Multiple(() =>
        {
            Assert.That(PureWorkoutSplit.Of(plan), Is.EqualTo(expected));
            Assert.That(PureWorkoutSplit.Of(PureWorkoutOutline.Create(plan)), Is.EqualTo(expected));
            Assert.That(expected.WarmUp + expected.Workout + expected.CoolDown, Is.EqualTo(plan.TotalDuration));
        });
    }

    [TestCase(true, true, "2 rounds · 7 min\nWarm-up\u00a0+3\u00a0min\u00a0· Cooldown\u00a0+2\u00a0min")]
    [TestCase(true, false, "2 rounds · 7 min\nWarm-up\u00a0+3\u00a0min")]
    [TestCase(false, true, "2 rounds · 7 min\nCooldown\u00a0+2\u00a0min")]
    [TestCase(false, false, "2 rounds · 7 min")]
    public void Summary_ListsOnlyThePartsTheWorkoutHas(bool warmUp, bool coolDown, string expected)
    {
        var plan = Plan(warmUp, coolDown);

        Assert.Multiple(() =>
        {
            Assert.That(_texts.Summary(plan), Is.EqualTo(expected));
            Assert.That(_texts.SportSummary(plan), Is.EqualTo($"Boxing · {expected}"));
            Assert.That(new WorkoutSummaryTexts(_texts).Create(PureWorkoutOutline.Create(plan)).Overview, Is.EqualTo(expected));
        });
    }

    [Test]
    public void Summary_InPolish_UsesThePhaseNames()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("pl");

        Assert.That(_texts.Summary(Plan()), Is.EqualTo("2 rundy · 7 min\nRozgrzewka\u00a0+3\u00a0min\u00a0· Wyciszenie\u00a0+2\u00a0min"));
    }

    [Test]
    public void EverySupportedLanguage_NamesBothPartsWithTheirMinutes()
    {
        foreach (var language in "en ar cs da de el es fi fil fr he hi id it ja ko ms nb nl pl pt-BR ro ru sv th tr uk vi zh-Hans zh-Hant".Split(' '))
        {
            AppResources.Culture = CultureInfo.GetCultureInfo(language);

            var lines = _texts.Summary(Plan()).Split('\n');

            Assert.That(lines, Has.Length.EqualTo(2), language);
            Assert.That(lines[1], Does.Contain($"{AppResources.ActiveWorkoutPhaseWarmUp}\u00a0+3").And.Contain($"{AppResources.ActiveWorkoutPhaseCoolDown}\u00a0+2")
                .And.Not.Contain("{"), language);
        }
    }

    [TestCase(true, true)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(false, false)]
    public void Split_OfCustomOptions_MatchesThePlannedWorkout(bool warmUp, bool coolDown)
    {
        var options = PureCustomWorkoutRequest.Defaults([CombatSport.Boxing], TrainingMode.HeavyBag, []) with { IncludeWarmUp = warmUp, IncludeCoolDown = coolDown };
        var planned = PureWorkoutRestOverride.Apply(
            new Domain.Planning.WorkoutPlanner().Plan(PureCustomWorkoutRequest.ToRequest(options, 4)), options.Rest);

        Assert.That(PureCustomWorkoutRequest.Split(options), Is.EqualTo(PureWorkoutSplit.Of(PureOptionalBlocks.Apply(planned, warmUp, coolDown))));
    }
}
