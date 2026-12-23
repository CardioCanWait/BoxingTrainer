using System.Globalization;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.StartWorkout.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.UserData;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using NSubstitute;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>The optional warm-up and cool-down: the saved choice, the plan that is actually started, the pop-up switches and the written summary of called rounds.</summary>
[TestFixture]
public sealed class OptionalBlocksTests
{
    private InMemoryUserPreferencesPort _store = null!;
    private UserPreferencesService _preferences = null!;
    private IAppNavigationService _navigation = null!;
    private WorkoutLaunchService _launcher = null!;

    [SetUp]
    public void SetUp()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("en");
        _store = new InMemoryUserPreferencesPort();
        _preferences = new UserPreferencesService(_store);
        _navigation = Substitute.For<IAppNavigationService>();
        _launcher = new WorkoutLaunchService(_navigation, _preferences, Substitute.For<IAppLogger>());
    }

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    private static WorkoutPlan Wrapped() => Workout(
        warmUp: Round("w", 120, 30, Exercise("w-d", "jumping-jacks", TechniqueCategory.WarmUp)),
        coolDown: Round("c", 90, 0, [.. Enumerable.Range(1, 3).Select(i => Exercise($"c-d{i}", "plank", TechniqueCategory.CoolDown))]));

    private static DrillPlan Exercise(string drillId, string id, TechniqueCategory category) =>
        new(drillId, WorkoutObjective.Technique, DrillExecutionMode.Conditioning, [new TechniqueCall(id, category)], TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));

    private static UserPreferences Choice(bool warmUp, bool coolDown) => UserPreferences.Default.WithOptionalBlocks(warmUp, coolDown);

    [TestCase(true, true)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(false, false)]
    public void Apply_RemovesDisabledBlocks(bool warmUp, bool coolDown)
    {
        var plan = PureOptionalBlocks.Apply(Wrapped(), warmUp, coolDown);

        Assert.Multiple(() =>
        {
            Assert.That(plan.WarmUp is not null, Is.EqualTo(warmUp));
            Assert.That(plan.CoolDown is not null, Is.EqualTo(coolDown));
            Assert.That(plan.Rounds, Is.EqualTo(Wrapped().Rounds));
            Assert.That(plan.Id == "w1", Is.EqualTo(warmUp && coolDown), "a shortened workout cannot resume a checkpoint of the full one");
            Assert.That(PureOptionalBlocks.SourceId(plan.Id), Is.EqualTo("w1"));
        });
    }

    [TestCase("session~no-1")]
    [TestCase("session~no-warm-up")]
    [TestCase("session~no-cool-down")]
    public void SourceId_LeavesAnIdThatMerelyLooksMarkedAlone(string id) => Assert.That(PureOptionalBlocks.SourceId(id), Is.EqualTo(id));

    [Test]
    public async Task Sheet_StartsTheShownChoiceEvenWhenItCannotBeSaved()
    {
        var sheet = await OpenSheetAsync(Wrapped());
        _store.Failure = new UserDataStoreException(UserDataStoreError.Unavailable, "down");

        sheet.IncludeWarmUp = false;
        await sheet.StartCommand.ExecuteAsync(null);

        Assert.That(_launcher.Pending!.WarmUp, Is.Null);
        Assert.That(_launcher.Pending.CoolDown, Is.Not.Null);
    }

    [Test]
    public void Apply_ToAPlanWithoutTheBlocks_ChangesNothing()
    {
        var plan = Workout();

        Assert.That(PureOptionalBlocks.Apply(plan, includeWarmUp: false, includeCoolDown: false), Is.SameAs(plan));
    }

    [Test]
    public void Preferences_WithoutFlags_DefaultToTrue()
    {
        const string json = """{"schemaVersion":1,"preferences":{"sport":"boxing","trainingMode":"heavyBag","equipment":[],"excludedTechniqueIds":[]}}""";

        var preferences = PureUserPreferencesJson.Deserialize(json);

        Assert.Multiple(() =>
        {
            Assert.That(preferences.IncludeWarmUp, Is.True);
            Assert.That(preferences.IncludeCoolDown, Is.True);
            Assert.That(preferences, Is.EqualTo(UserPreferences.Default));
        });
    }

    [Test]
    public void Preferences_RoundTripTheChoice()
    {
        var restored = PureUserPreferencesJson.Deserialize(PureUserPreferencesJson.Serialize(Choice(false, false)));

        Assert.Multiple(() =>
        {
            Assert.That(restored, Is.EqualTo(Choice(false, false)));
            Assert.That(restored, Is.Not.EqualTo(UserPreferences.Default));
        });
    }

    [Test]
    public async Task Start_HonoursTheSavedChoice()
    {
        _store.Stored = Choice(warmUp: false, coolDown: true);

        await _launcher.StartAsync(Wrapped());

        Assert.That(_launcher.Pending!.WarmUp, Is.Null);
        Assert.That(_launcher.Pending.CoolDown, Is.Not.Null);
        await _navigation.Received(1).NavigateToActiveWorkoutAsync();
    }

    [Test]
    public async Task Start_WhenTheChoiceCannotBeRead_RunsTheWholeWorkout()
    {
        _store.Failure = new UserDataStoreException(UserDataStoreError.Unavailable, "down");

        await _launcher.StartAsync(Wrapped());

        Assert.That(_launcher.Pending, Is.EqualTo(PureCalmBlocks.Apply(Wrapped(), [])));
        Assert.That(_launcher.Pending!.CoolDown, Is.EqualTo(Wrapped().CoolDown));
    }

    private async Task<StartWorkoutSheetViewModel> OpenSheetAsync(WorkoutPlan plan, string? subtitle = null)
    {
        StartWorkoutSheetViewModel? shown = null;
        _navigation.ShowStartWorkoutSheetAsync(Arg.Do<StartWorkoutSheetViewModel>(vm => shown = vm), Arg.Any<PopupCloser>()).Returns(Task.CompletedTask);
        var texts = new WorkoutTexts();
        await new StartWorkoutSheetService(_navigation, _launcher, _preferences, texts, Substitute.For<IAppLogger>()).ShowAsync("Power", subtitle ?? texts.Summary(plan), plan);
        return shown!;
    }

    [Test]
    public async Task Start_WithoutThePopUp_ReplacesAFightingCoolDown()
    {
        await _launcher.StartAsync(Workout(coolDown: Round("c", 90, 0, CalledDrill("c-d"))));

        Assert.That(_launcher.Pending!.CoolDown!.Drills.SelectMany(d => d.Techniques).Select(t => t.Category), Has.All.EqualTo(TechniqueCategory.CoolDown));
    }

    [Test]
    public async Task Sheet_ShowsTheSavedChoiceAndTheLengthItGives()
    {
        _store.Stored = Choice(warmUp: false, coolDown: true);

        var sheet = await OpenSheetAsync(Wrapped());

        Assert.Multiple(() =>
        {
            Assert.That(sheet.HasWarmUp, Is.True);
            Assert.That(sheet.HasCoolDown, Is.True);
            Assert.That(sheet.IncludeWarmUp, Is.False);
            Assert.That(sheet.Subtitle, Is.EqualTo("2 rounds · 7 min\nCooldown\u00a0+3\u00a0min"));
        });
    }

    [Test]
    public async Task Sheet_SwitchingABlockSavesTheChoiceUpdatesTheLengthAndStartsAccordingly()
    {
        var sheet = await OpenSheetAsync(Wrapped());
        Assert.That(sheet.Subtitle, Is.EqualTo("2 rounds · 7 min\nWarm-up\u00a0+4\u00a0min\u00a0· Cooldown\u00a0+3\u00a0min"));

        sheet.IncludeWarmUp = false;
        sheet.IncludeCoolDown = false;
        await sheet.StartCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(sheet.Subtitle, Is.EqualTo("2 rounds · 7 min"));
            Assert.That(_store.Stored, Is.EqualTo(Choice(false, false)));
            Assert.That(_launcher.Pending!.WarmUp, Is.Null);
            Assert.That(_launcher.Pending.CoolDown, Is.Null);
        });
    }

    [Test]
    public async Task Sheet_ForAStoredFightingWarmUp_ShowsTheLengthOfTheReplacement()
    {
        var stored = Workout(warmUp: Round("w", 600, 0, CalledDrill("w-d")), coolDown: Round("c", 90, 0, CalledDrill("c-d")));
        var calm = PureCalmBlocks.Apply(stored, []);
        var texts = new WorkoutTexts();

        var sheet = await OpenSheetAsync(stored);
        var opened = sheet.Subtitle;
        sheet.IncludeWarmUp = false;

        Assert.Multiple(() =>
        {
            Assert.That(PureWorkoutSummary.Minutes(calm), Is.Not.EqualTo(PureWorkoutSummary.Minutes(stored)));
            Assert.That(texts.Summary(stored), Is.EqualTo(texts.Summary(calm)), "the list shows the same length as the pop-up");
            Assert.That(opened, Is.EqualTo(texts.Summary(calm)));
            Assert.That(sheet.Subtitle, Is.EqualTo(texts.Summary(PureOptionalBlocks.Apply(calm, includeWarmUp: false, includeCoolDown: true))));
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Sheet_WhenExclusionsShortenTheReplacement_ShowsTheShorterLength(bool namingTheSport)
    {
        var stored = Workout(warmUp: Round("w", 600, 0, CalledDrill("w-d")));
        // Exclusions only shorten a warm-up with nothing left in it: otherwise it keeps its set length.
        string[] excluded = [.. TechniqueCatalog.Default.InCategory(TechniqueCategory.WarmUp).Select(t => t.Id)];
        _store.Stored = new UserPreferences([CombatSport.Boxing], TrainingMode.HeavyBag, excludedTechniqueIds: excluded);
        var texts = new WorkoutTexts();
        Func<WorkoutPlan, string> summary = namingTheSport ? texts.SportSummary : texts.Summary;

        var sheet = await OpenSheetAsync(stored, summary(stored));

        Assert.Multiple(() =>
        {
            Assert.That(summary(PureCalmBlocks.Apply(stored, excluded)), Is.Not.EqualTo(summary(stored)));
            Assert.That(sheet.Subtitle, Is.EqualTo(summary(PureCalmBlocks.Apply(stored, excluded))));
        });
    }

    [Test]
    public async Task Sheet_ForAWorkoutWithoutTheBlocks_OffersNoSwitches()
    {
        var sheet = await OpenSheetAsync(Workout());

        Assert.That(sheet.HasWarmUp, Is.False);
        Assert.That(sheet.HasCoolDown, Is.False);
    }

    [Test]
    public void Summary_GroupsCalledCombinations()
    {
        static DrillPlan Call(string id, bool finisher = false) =>
            new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, [Jab(), Cross()], TimeSpan.FromSeconds(finisher ? 30 : 5),
                TimeSpan.FromMilliseconds(450), isFinisher: finisher, performTime: TimeSpan.FromSeconds(4));
        var plan = Workout([Round("r1", 120, 0, Call("a"), Call("b"), Call("c"), Call("f", finisher: true))]);

        var drills = new WorkoutSummaryTexts(new WorkoutTexts()).Create(PureWorkoutOutline.Create(plan)).Blocks.Single().Drills;

        Assert.Multiple(() =>
        {
            Assert.That(drills.Select(d => d.Description).ToArray(), Is.EqualTo(new[] { string.Empty, "Repeated for 0:30" }));
            Assert.That(drills[0].Techniques, Is.EqualTo("Jab – Cross ×3"));
            Assert.That(drills[1].Techniques, Is.EqualTo("Jab – Cross"));
            Assert.That(drills[1].IsFinisher, Is.True);
        });
    }
}
