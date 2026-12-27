using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

[TestFixture]
public sealed class TimingPaceBoundTests
{
    private InMemorySettings _settings = null!;
    private ExecutionTestRig _rig = null!;

    [SetUp]
    public void SetUp()
    {
        _settings = new InMemorySettings();
        _rig = new ExecutionTestRig();
    }

    [Test]
    public void PerformanceTimeBoundUpdates_KeepTheBoundPairValidAndIgnoreMaUiThumbCoercion()
    {
        var performance = new PerformanceTimeViewModel(new PerformanceTimeService(_settings), Substitute.For<IAppLogger>());
        performance.SetPace(50);
        var minimum = performance.MinimumPercent;
        var maximum = performance.MaximumPercent;
        var boundSliderPosition = performance.SliderPosition;
        var notifications = new List<string>();
        performance.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(PerformanceTimeViewModel.MinimumPercent))
            {
                minimum = performance.MinimumPercent;
                notifications.Add("minimum");
            }
            else if (args.PropertyName == nameof(PerformanceTimeViewModel.MaximumPercent))
            {
                maximum = performance.MaximumPercent;
                notifications.Add("maximum");
            }
            else if (args.PropertyName == nameof(PerformanceTimeViewModel.SliderPosition))
            {
                boundSliderPosition = performance.SliderPosition;
            }

            Assert.That(minimum, Is.LessThanOrEqualTo(maximum), "the bound slider never observes Minimum greater than Maximum");
            if (boundSliderPosition < minimum)
            {
                boundSliderPosition = minimum;
                performance.SliderPosition = boundSliderPosition;
            }
            else if (boundSliderPosition > maximum)
            {
                boundSliderPosition = maximum;
                performance.SliderPosition = boundSliderPosition;
            }
        };

        performance.SetPace(1000);

        Assert.Multiple(() =>
        {
            Assert.That(notifications, Is.EqualTo(new[] { "minimum", "maximum" }));
            Assert.That((performance.MinimumPercent, performance.MaximumPercent), Is.EqualTo((3, 20)));
            Assert.That(performance.SliderPosition, Is.EqualTo(10));
        });
    }

    [Test]
    public void VoiceSpeedBoundUpdates_ExpandMaximumBeforeMinimumAcrossDisjointRanges()
    {
        var voice = new VoiceSpeedViewModel(new VoiceSpeedService(_settings), Substitute.For<IAppLogger>());
        voice.SetPace(50);
        var minimum = voice.MinimumPercent;
        var maximum = voice.MaximumPercent;
        var boundSliderPosition = voice.SliderPosition;
        var notifications = new List<string>();
        voice.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(VoiceSpeedViewModel.MinimumPercent))
            {
                minimum = voice.MinimumPercent;
                notifications.Add("minimum");
            }
            else if (args.PropertyName == nameof(VoiceSpeedViewModel.MaximumPercent))
            {
                maximum = voice.MaximumPercent;
                notifications.Add("maximum");
            }

            Assert.That(minimum, Is.LessThanOrEqualTo(maximum), "the bound slider never observes Minimum greater than Maximum");
            if (boundSliderPosition < minimum)
            {
                boundSliderPosition = minimum;
                voice.SliderPosition = boundSliderPosition;
            }
            else if (boundSliderPosition > maximum)
            {
                boundSliderPosition = maximum;
                voice.SliderPosition = boundSliderPosition;
            }
        };

        voice.SetPace(1000);

        Assert.Multiple(() =>
        {
            Assert.That(notifications, Is.EqualTo(new[] { "maximum", "minimum" }));
            Assert.That((voice.MinimumPercent, voice.MaximumPercent), Is.EqualTo((123, 154)));
            Assert.That(voice.SliderPosition, Is.InRange(voice.MinimumPercent, voice.MaximumPercent));
        });
    }

    [Test]
    public async Task ResetTiming_ResetsLiveWorkoutPaceWithOnePaceAdjustment()
    {
        var round = WorkoutPlanFixtures.Round("live", 6, 0, WorkoutPlanFixtures.Drill("live-drill", DrillExecutionMode.IndividualCommands, 6));
        var run = _rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout([round])));
        for (var index = 0; index < 30 && _rig.Engine.Snapshot?.State != WorkoutExecutionState.Active; index++)
        {
            await _rig.Pump(TimeSpan.FromMilliseconds(50));
        }

        Assert.That(_rig.Engine.Snapshot?.State, Is.EqualTo(WorkoutExecutionState.Active));
        Assert.That(_rig.Control.Handle(new AdjustPaceCommand(PaceDirection.Faster)), Is.EqualTo(120));
        var coach = CreateCoach();
        coach.ShowCommandSpacing = true;
        await coach.LoadCommand.ExecuteAsync(null);
        await coach.ResetTimingCommand.ExecuteAsync(null);

        Assert.That(_rig.Engine.Snapshot!.PacePercent, Is.EqualTo(PurePaceLadder.NominalPercent));
        var summary = await _rig.PumpUntilDone(run, TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(50));
        Assert.That(summary.PaceAdjustments.Select(adjustment => adjustment.PacePercent), Is.EqualTo(new[] { 120, 100 }));
    }

    private CoachSetupViewModel CreateCoach()
    {
        var manifests = Substitute.For<IAudioManifestPort>();
        manifests.ListVoicesAsync(Arg.Any<CancellationToken>()).Returns(_ => new ValueTask<IReadOnlyList<VoicePackInfo>>(
            [new VoicePackInfo("a", "Alex", "en-US")]));
        var style = new VoiceCueStyleService(_settings);
        var timing = new PerformanceTimeService(_settings);
        var spacing = new CommandSpacingService(_settings);
        return new CoachSetupViewModel(
            style,
            new VoiceSelectionService(_settings, manifests),
            new VoiceSampleService(_rig.Audio, style, _rig.Registry, spacing, performanceTime: timing, timeProvider: _rig.Clock),
            new CommandSpacingViewModel(spacing, Substitute.For<IAppLogger>()),
            new VoiceSpeedViewModel(new VoiceSpeedService(_settings), Substitute.For<IAppLogger>()),
            new PerformanceTimeViewModel(timing, Substitute.For<IAppLogger>()),
            Substitute.For<IAppNavigationService>(),
            _rig.Engine,
            AdaptationFixtures.Service(),
            new ActiveWorkoutTexts(),
            Substitute.For<IAppLogger>());
    }
}
