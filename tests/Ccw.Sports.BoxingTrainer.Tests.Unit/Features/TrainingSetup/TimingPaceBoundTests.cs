using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Adaptation;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>How the coach settings follow the workout pace: slider bounds that stay valid while they change, and a tempo that is stored in the order it was chosen.</summary>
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
        var minimum = performance.Minimum;
        var maximum = performance.Maximum;
        var boundSliderPosition = performance.SliderPosition;
        var notifications = new List<string>();
        performance.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(PerformanceTimeViewModel.Minimum))
            {
                minimum = performance.Minimum;
                notifications.Add("minimum");
            }
            else if (args.PropertyName == nameof(PerformanceTimeViewModel.Maximum))
            {
                maximum = performance.Maximum;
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
            Assert.That((performance.Minimum, performance.Maximum), Is.EqualTo((3, 20)));
            Assert.That(performance.SliderPosition, Is.EqualTo(10));
        });
    }

    [Test]
    public void VoiceSpeedBoundUpdates_ExpandMaximumBeforeMinimumAcrossDisjointRanges()
    {
        var voice = new VoiceSpeedViewModel(new VoiceSpeedService(_settings), Substitute.For<IAppLogger>());
        voice.SetPace(50);
        var minimum = voice.Minimum;
        var maximum = voice.Maximum;
        var boundSliderPosition = voice.SliderPosition;
        var notifications = new List<string>();
        voice.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(VoiceSpeedViewModel.Minimum))
            {
                minimum = voice.Minimum;
                notifications.Add("minimum");
            }
            else if (args.PropertyName == nameof(VoiceSpeedViewModel.Maximum))
            {
                maximum = voice.Maximum;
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
            Assert.That((voice.Minimum, voice.Maximum), Is.EqualTo((123, 154)));
            Assert.That(voice.SliderPosition, Is.InRange(voice.Minimum, voice.Maximum));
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

    [Test]
    public async Task ResetWhileATempoSaveIsRunning_IsStoredLast()
    {
        var profiles = new HeldTrainingProfilePort();
        var coach = await OpenAsync(profiles);

        coach.TempoSliderPosition = 160;
        var running = coach.SaveTempoCommand.ExecuteAsync(null);
        coach.TempoSliderPosition = 140;
        var reset = coach.ResetTimingCommand.ExecuteAsync(null);
        profiles.Release();
        await Task.WhenAll(running, reset);

        Assert.That(profiles.Stored!.PacePercent, Is.EqualTo(PurePaceLadder.NominalPercent));
        Assert.That(coach.TempoPercent, Is.EqualTo(100));
    }

    [Test]
    public async Task LoadingWhileTempoSavesAreRunning_ShowsAndKeepsTheLatestTempo()
    {
        var profiles = new HeldTrainingProfilePort();
        var coach = await OpenAsync(profiles);

        coach.TempoSliderPosition = 160;
        var running = coach.SaveTempoCommand.ExecuteAsync(null);
        coach.TempoSliderPosition = 140;
        var latestTempo = coach.TempoPercent;
        var queued = coach.SaveTempoCommand.ExecuteAsync(null);
        var loading = coach.LoadCommand.ExecuteAsync(null);
        profiles.Release();
        await Task.WhenAll(running, queued, loading);

        Assert.That(coach.TempoPercent, Is.EqualTo(latestTempo));
        var reopened = await OpenAsync(profiles);
        Assert.That(reopened.TempoPercent, Is.EqualTo(latestTempo), "the stored pace is the one shown");
    }

    [TestCase(true, TestName = "ATempoSavedWhileThePageIsLoading_IsKept")]
    [TestCase(false, TestName = "ATempoStillBeingChosenWhileThePageIsLoading_IsKept")]
    public async Task ATempoChosenWhileThePageIsLoading_IsKept(bool settlesBeforeTheLoadEnds)
    {
        var profiles = new HeldTrainingProfilePort();
        profiles.Release();
        var coach = await OpenAsync(profiles);

        var answer = profiles.HoldNextLoad();
        var loading = coach.LoadCommand.ExecuteAsync(null);
        coach.TempoSliderPosition = 140;
        var latestTempo = coach.TempoPercent;
        if (settlesBeforeTheLoadEnds)
        {
            await coach.SaveTempoCommand.ExecuteAsync(null);
        }

        answer.SetResult();
        await loading;

        Assert.That(coach.TempoPercent, Is.EqualTo(latestTempo));
        await coach.SaveTempoCommand.ExecuteAsync(null);
        var reopened = await OpenAsync(profiles);
        Assert.That(reopened.TempoPercent, Is.EqualTo(latestTempo));
    }

    [Test]
    public async Task LeavingBeforeTheStoredTempoIsShown_DoesNotReplaceIt()
    {
        var profiles = new HeldTrainingProfilePort { Stored = new AdaptationProfile(140, 0) };
        profiles.Release();
        var answer = profiles.HoldNextLoad();
        var coach = CreateCoach(new FeedbackAdaptationService(profiles, new InMemoryWorkoutHistoryPort()));
        coach.ShowCommandSpacing = true;

        var loading = coach.LoadCommand.ExecuteAsync(null);
        await coach.SaveTempoCommand.ExecuteAsync(null);
        answer.SetResult();
        await loading;

        Assert.That(profiles.Stored!.PacePercent, Is.EqualTo(140));
    }

    [Test]
    public async Task TheSaveFailureMessage_GoesAwayWhenALaterTempoIsStored()
    {
        var profiles = new HeldTrainingProfilePort();
        var coach = await OpenAsync(profiles);

        coach.TempoSliderPosition = 160;
        var failing = coach.SaveTempoCommand.ExecuteAsync(null);
        coach.TempoSliderPosition = 140;
        Assert.That(coach.SaveTempoCommand.CanExecute(null), Is.True, "releasing the slider again is not ignored during a save");
        var later = coach.SaveTempoCommand.ExecuteAsync(null);
        profiles.ReleaseWithOneFailure();
        await Task.WhenAll(failing, later);

        Assert.That(coach.HasSaveFailed, Is.False);
        Assert.That(profiles.Stored, Is.Not.Null);
    }

    private async Task<CoachSetupViewModel> OpenAsync(ITrainingProfilePort profiles)
    {
        var coach = CreateCoach(new FeedbackAdaptationService(profiles, new InMemoryWorkoutHistoryPort()));
        coach.ShowCommandSpacing = true;
        await coach.LoadCommand.ExecuteAsync(null);
        return coach;
    }

    /// <summary>A profile store that answers only when the test lets it, like a slow disk.</summary>
    private sealed class HeldTrainingProfilePort : ITrainingProfilePort
    {
        private readonly TaskCompletionSource _released = new();
        private TaskCompletionSource? _heldLoad;
        private bool _failNext;

        public AdaptationProfile? Stored { get; set; }

        public void Release() => _released.SetResult();

        public void ReleaseWithOneFailure()
        {
            _failNext = true;
            Release();
        }

        /// <summary>The next read answers with what is stored when it starts, once the returned source completes.</summary>
        public TaskCompletionSource HoldNextLoad() => _heldLoad = new TaskCompletionSource();

        public async Task<AdaptationProfile?> LoadAsync(CancellationToken cancellationToken = default)
        {
            var (stored, held) = (Stored, _heldLoad);
            _heldLoad = null;
            if (held is not null)
            {
                await held.Task;
            }

            return stored;
        }

        public async Task SaveAsync(AdaptationProfile profile, CancellationToken cancellationToken = default)
        {
            await _released.Task;
            if (_failNext)
            {
                _failNext = false;
                throw new UserDataStoreException(UserDataStoreError.Unavailable, "down");
            }

            Stored = profile;
        }
    }

    private CoachSetupViewModel CreateCoach(FeedbackAdaptationService? adaptation = null)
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
            adaptation ?? AdaptationFixtures.Service(),
            new ActiveWorkoutTexts(),
            Substitute.For<IAppLogger>());
    }
}
