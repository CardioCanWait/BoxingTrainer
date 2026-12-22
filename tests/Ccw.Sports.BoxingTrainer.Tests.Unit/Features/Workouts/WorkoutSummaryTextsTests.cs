using System.Globalization;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui;
using Ccw.Sports.BoxingTrainer.Maui.Features.Summary.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;
using NSubstitute;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts.WorkoutPlanFixtures;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

/// <summary>
/// Tests of the written workout summary in English: the goal and its explanation, block headings with lengths, focus, intervals, rests, how every drill mode is phrased,
/// the technique names, the seconds rounding, and the page's view model and launcher. English keeps the expected sentences readable.
/// </summary>
[TestFixture]
public sealed class WorkoutSummaryTextsTests
{
    private readonly WorkoutSummaryTexts _texts = new(new WorkoutTexts());

    [SetUp]
    public void SetUp() => AppResources.Culture = CultureInfo.GetCultureInfo("en");

    [TearDown]
    public void TearDown() => AppResources.Culture = null;

    private WorkoutSummaryView Create(WorkoutPlan plan) => _texts.Create(PureWorkoutOutline.Create(plan));

    [Test]
    public void Create_ShowsGoalExplanationAndOverview()
    {
        var view = Create(Workout());

        Assert.That(view.GoalLine, Is.EqualTo("Goal: Technique"));
        Assert.That(view.GoalExplanation, Is.EqualTo(AppResources.FocusTechniqueDescription).And.Not.Empty);
        Assert.That(view.Overview, Is.EqualTo("2 rounds · 7 min"));
    }

    [Test]
    public void Create_EveryGoalHasItsOwnExplanation()
    {
        var explanations = Enum.GetValues<WorkoutObjective>().Select(_texts.GoalExplanation).ToList();

        Assert.That(explanations, Has.All.Not.Empty);
        Assert.That(explanations.Distinct().Count(), Is.EqualTo(explanations.Count));
    }

    [Test]
    public void Create_NamesBlocksWithLengthAndShowsRestsBetweenThem()
    {
        var view = Create(Workout([Round("r1", 180, 60), Round("r2", 180, 45)], warmUp: Round("w", 120, 30), coolDown: Round("c", 90, 0)));

        Assert.That(view.Blocks.Select(b => b.Title), Is.EqualTo(new[] { "Warm-up · 2:00", "Round 1 · 3:00", "Round 2 · 3:00", "Cooldown · 1:30" }));
        Assert.That(view.Blocks.Select(b => b.Rest), Is.EqualTo(new[] { "Rest 0:30", "Rest 1:00", "Rest 0:45", null }));
    }

    [Test]
    public void Create_ShowsFocusOnlyWhenARoundTrainsSomethingElse()
    {
        var power = new RoundPlan("r1", WorkoutObjective.SpeedAndPower, TimeSpan.FromSeconds(180), [Drill("d1")], 5, TimeSpan.FromSeconds(60));

        var view = Create(Workout([power, Round("r2")]));

        Assert.That(view.Blocks.Select(b => b.Focus), Is.EqualTo(new[] { "Focus: Power & Explosiveness", null }));
    }

    [Test]
    public void Create_ListsTechniquesByLocalizedName()
    {
        var drill = Create(Workout([Round("r1", 180, 60, Drill("d1"))])).Blocks.Single().Drills.Single();

        Assert.That(drill.Techniques, Is.EqualTo("Jab – Cross"));
    }

    [Test]
    public void Create_ShowsCalledCombinationProgressionAndCountsOnlyAdjacentRepeats()
    {
        var first = CalledDrill("first");
        var repeated = CalledDrill("repeated");
        var longer = new DrillPlan("longer", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [Jab(), Cross(), new TechniqueCall("lead-hook", TechniqueCategory.Punch, StanceLimb.LeadHand)],
            TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(450), performTime: TimeSpan.FromSeconds(4));
        var repeatAgain = CalledDrill("repeat-again");

        var drills = Create(Workout([Round("r1", 180, 60, first, repeated, longer, repeatAgain)]))
            .Blocks.Single().Drills;

        Assert.That(drills.Select(drill => drill.Techniques).ToArray(), Is.EqualTo(new[]
        {
            "Jab – Cross ×2", "Jab – Cross – Left hook", "Jab – Cross",
        }));
        Assert.That(drills.Select(drill => drill.Description).ToArray(), Is.EqualTo(new[] { string.Empty, string.Empty, string.Empty }));
        Assert.That(drills.Select(drill => drill.HasDescription).ToArray(), Is.EqualTo(new[] { false, false, false }));
    }

    [Test]
    public void Create_ShowsRepeatedInterleavedCycleInPositionOrder()
    {
        static DrillPlan Call(string id, IReadOnlyList<TechniqueCall> techniques) =>
            new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, techniques,
                TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(450), performTime: TimeSpan.FromSeconds(4));

        var calls = new[]
        {
            Call("jab-1", [Jab()]),
            Call("cross-1", [Cross()]),
            Call("jab-2", [Jab()]),
            Call("cross-2", [Cross()]),
        };

        var drills = Create(Workout([Round("r1", 180, 60, calls)])).Blocks.Single().Drills;

        Assert.That(drills.Select(drill => drill.Techniques), Is.EqualTo(new[] { "Jab ×2", "Cross ×2" }));
    }

    [Test]
    public void Create_ShowsThreeStageProgressionWithFiveCallsEach()
    {
        static DrillPlan Call(string id, IReadOnlyList<TechniqueCall> techniques) =>
            new(id, WorkoutObjective.Technique, DrillExecutionMode.CalledCombination, techniques,
                TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(450), performTime: TimeSpan.FromSeconds(4));

        var jabCrossHook = new[] { Jab(), Cross(), new TechniqueCall("lead-hook", TechniqueCategory.Punch, StanceLimb.LeadHand) };
        var jabCrossHookLowKick = jabCrossHook.Append(new TechniqueCall("rear-low-kick", TechniqueCategory.Kick, StanceLimb.RearLeg, TargetLevel.Low)).ToArray();
        var jabCrossHookLowKickUppercut = jabCrossHookLowKick.Append(new TechniqueCall("rear-uppercut", TechniqueCategory.Punch, StanceLimb.RearHand)).ToArray();
        var calls = Enumerable.Range(0, 5).Select(index => Call($"jab-cross-hook-{index}", jabCrossHook))
            .Concat(Enumerable.Range(0, 5).Select(index => Call($"low-kick-{index}", jabCrossHookLowKick)))
            .Concat(Enumerable.Range(0, 5).Select(index => Call($"uppercut-{index}", jabCrossHookLowKickUppercut)))
            .ToArray();

        var drills = Create(Workout([Round("r1", 180, 60, calls)])).Blocks.Single().Drills;

        Assert.That(drills.Select(drill => drill.Techniques).ToArray(), Is.EqualTo(new[]
        {
            "Jab – Cross – Left hook ×5",
            "Jab – Cross – Left hook – Right low kick ×5",
            "Jab – Cross – Left hook – Right low kick – Right uppercut ×5",
        }));
    }

    [Test]
    public void Create_HidesLegacyCallsWithoutMergingAcrossTheirBoundary()
    {
        var removed = new TechniqueCall("switch-stance", TechniqueCategory.Footwork);
        var emptyCall = new DrillPlan("legacy-call", WorkoutObjective.Technique, DrillExecutionMode.CalledCombination,
            [removed], TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(450), performTime: TimeSpan.FromSeconds(3));
        var mixedSequence = new DrillPlan("legacy-sequence", WorkoutObjective.Technique, DrillExecutionMode.ContinuousSequence,
            [Jab(), removed, Cross()], TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(2));
        var drills = Create(Workout([Round("r1", 180, 60, CalledDrill("valid-call"), CalledDrill("valid-call-again"), emptyCall,
            CalledDrill("valid-call-third"), CalledDrill("valid-call-fourth"), mixedSequence)]))
            .Blocks.Single().Drills;

        Assert.Multiple(() =>
        {
            Assert.That(drills, Has.Count.EqualTo(3));
            Assert.That(drills[0].Description, Is.Empty);
            Assert.That(drills.Select(drill => drill.Techniques).ToArray(), Is.EqualTo(new[]
            {
                "Jab – Cross ×2",
                "Jab – Cross ×2",
                "Jab – Cross",
            }));
            Assert.That(drills.Any(drill => drill.Techniques.Contains("switch-stance", StringComparison.Ordinal)), Is.False);
        });
    }

    [TestCase(DrillExecutionMode.IndividualCommands, "Each move called separately, about every 2 s")]
    [TestCase(DrillExecutionMode.ContinuousSequence, "One flowing sequence, called by the coach")]
    [TestCase(DrillExecutionMode.CoachPacedRepetition, "Coach repeats it about every 6 s")]
    [TestCase(DrillExecutionMode.TimedSelfPacedRepetition, "You repeat it on your own for 1:00; the coach stays quiet")]
    [TestCase(DrillExecutionMode.Conditioning, "Conditioning for 1:00")]
    public void Create_PhrasesEveryDrillMode(DrillExecutionMode mode, string expected)
    {
        var drill = Create(Workout([Round("r1", 180, 60, Drill("d1", mode, 60))])).Blocks.Single().Drills.Single();

        Assert.That(drill.Description, Is.EqualTo(expected));
        Assert.That(drill.IsFinisher, Is.False);
    }

    [Test]
    public void Create_ShowsFractionalCadenceWithOneDecimal()
    {
        var drill = new DrillPlan("d1", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, [Jab()], TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(2.5));

        var view = Create(Workout([Round("r1", 180, 60, drill)]));

        Assert.That(view.Blocks.Single().Drills.Single().Description, Is.EqualTo("Each move called separately, about every 2.5 s"));
    }

    [Test]
    public void Create_MarksFinisherAndShowsIntervals()
    {
        var finisher = new DrillPlan("f1", WorkoutObjective.SpeedAndPower, DrillExecutionMode.Conditioning, [Jab()], TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(1), isFinisher: true);
        var intervals = new IntervalSchedule(TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(10), 4);
        var round = new RoundPlan("r1", WorkoutObjective.Technique, TimeSpan.FromSeconds(180), [finisher], 7, TimeSpan.FromSeconds(60), intervals);

        var block = Create(Workout([round])).Blocks.Single();

        Assert.That(block.Drills.Single().FinisherLabel, Is.EqualTo("Finisher"));
        Assert.That(block.Intervals, Is.EqualTo("0:20 work, 0:10 rest, 4 times"));
    }

    [Test]
    public void TechniqueName_IsLocalizedForEveryTechniqueInTheCatalog()
    {
        foreach (var technique in TechniqueCatalog.Default.All)
        {
            var name = _texts.TechniqueName(technique.Id);
            Assert.That(name, Is.Not.Empty.And.Not.EqualTo(technique.Id), $"No localized name for '{technique.Id}'.");
        }
    }

    [Test]
    public void TechniqueName_ShowsAnUnknownKeyAsItIs() => Assert.That(_texts.TechniqueName("future-move"), Is.EqualTo("future-move"));

    [Test]
    public void TechniqueName_FollowsTheChosenLanguage()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("pl");

        Assert.That(_texts.TechniqueName("lead-hook"), Is.EqualTo("Lewy sierp"));
        Assert.That(_texts.TechniqueName("lead-uppercut"), Is.EqualTo("Lewy hak"));
    }

    [Test]
    public void ComboText_OnTheActiveWorkoutScreenFollowsTheChosenLanguage()
    {
        var drill = new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands,
            [new TechniqueCall("jab", TechniqueCategory.Punch), new TechniqueCall("cross", TechniqueCategory.Punch), new TechniqueCall("lead-hook", TechniqueCategory.Punch)],
            TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2));
        var workoutTexts = new WorkoutTexts();

        Assert.That(workoutTexts.MoveNames(drill), Is.EqualTo(new[] { "Jab", "Cross", "Left hook" }));

        AppResources.Culture = CultureInfo.GetCultureInfo("pl");

        Assert.That(workoutTexts.MoveNames(drill), Is.EqualTo(new[] { "Lewy prosty", "Prawy prosty", "Lewy sierp" }));
    }

    [Test]
    public void ComboText_NumericModeNumbersOnlyTheSixStandardPunches()
    {
        AppResources.Culture = CultureInfo.GetCultureInfo("pl");
        var workoutTexts = new WorkoutTexts();
        var calls = TechniqueCatalog.Default.All
            .Select(technique => new TechniqueCall(technique.Id, technique.Category, technique.Limb, technique.TargetLevel))
            .ToArray();
        var drill = new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, calls, TimeSpan.FromMinutes(2), TimeSpan.FromSeconds(1));
        var namedMoves = workoutTexts.MoveNames(drill, TechniqueCueStyle.Names);
        var numberedMoves = workoutTexts.MoveNames(drill, TechniqueCueStyle.Numbers);
        var expectedNumbers = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["jab"] = "1",
            ["cross"] = "2",
            ["lead-hook"] = "3",
            ["rear-hook"] = "4",
            ["lead-uppercut"] = "5",
            ["rear-uppercut"] = "6",
        };

        Assert.That(calls, Has.Length.EqualTo(TechniqueCatalog.Default.All.Length));
        Assert.That(numberedMoves, Has.Count.EqualTo(calls.Length));
        for (var index = 0; index < calls.Length; index++)
        {
            var id = calls[index].TechniqueId;
            if (expectedNumbers.TryGetValue(id, out var number))
            {
                Assert.That(numberedMoves[index], Is.EqualTo(number), $"Unexpected numeric cue for '{id}'.");
            }
            else
            {
                Assert.That(numberedMoves[index], Is.EqualTo(namedMoves[index]), $"Unnumbered technique '{id}' must retain its localized name.");
                Assert.That(numberedMoves[index], Is.Not.EqualTo(id), $"Unnumbered technique '{id}' must not fall back to its raw id.");
            }
        }
    }

    [TestCase(4.0, 4.0)]
    [TestCase(2.5, 2.5)]
    [TestCase(2.54, 2.5)]
    [TestCase(2.55, 2.6)]
    [TestCase(0.04, 0.0)]
    [TestCase(-3.0, 0.0)]
    public void Seconds_RoundsToOneDecimalAndNeverGoesNegative(double seconds, double expected) =>
        Assert.That(PureWorkoutSummary.Seconds(TimeSpan.FromSeconds(seconds)), Is.EqualTo(expected));

    [Test]
    public void ViewModel_LoadShowsThePendingWorkoutAndDoesNothingWithoutOne()
    {
        var viewModel = new WorkoutSummaryViewModel(_texts, Substitute.For<IAppLogger>());

        viewModel.LoadCommand.Execute(null);
        Assert.That(viewModel.Blocks, Is.Empty);
        Assert.That(viewModel.GoalLine, Is.Empty);
        Assert.That(viewModel.HasSummary, Is.False);

        ((IQueryAttributable)viewModel).ApplyQueryAttributes(new Dictionary<string, object> { [WorkoutSummaryViewModel.PlanQueryKey] = Workout() });
        viewModel.LoadCommand.Execute(null);

        Assert.That(viewModel.GoalLine, Is.EqualTo("Goal: Technique"));
        Assert.That(viewModel.Blocks, Has.Count.EqualTo(2));
        Assert.That(viewModel.HasSummary, Is.True);
        Assert.That(viewModel.HasGeneratedAtUtc, Is.False);
    }

    [Test]
    public void ViewModel_LoadFormatsTimestampInUtcAndShowsItsLabel()
    {
        var source = Workout();
        var plan = new WorkoutPlan(source.Id, source.Sport, source.RulesetId, source.Objective, source.SkillLevel, source.TrainingMode, source.Intensity,
            source.Rounds, source.WarmUp, source.CoolDown, generatedAtUtc: new DateTimeOffset(2026, 12, 18, 22, 30, 0, TimeSpan.FromHours(2)));
        var viewModel = new WorkoutSummaryViewModel(_texts, Substitute.For<IAppLogger>());
        ((IQueryAttributable)viewModel).ApplyQueryAttributes(new Dictionary<string, object> { [WorkoutSummaryViewModel.PlanQueryKey] = plan });

        viewModel.LoadCommand.Execute(null);

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.HasGeneratedAtUtc, Is.True);
            Assert.That(viewModel.GeneratedAtUtc, Is.EqualTo("Generated: 2026-12-18 20:30 UTC"));
        });
    }
}
