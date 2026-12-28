using Ccw.Foundation.Logging.Abstractions;
using Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Services;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Adaptation;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Maui.Features.TrainingSetup.ViewModels;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Navigation;
using Ccw.Sports.BoxingTrainer.Maui.UiServices.Workout;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.TrainingSetup;

/// <summary>The coach choices of the tour and the settings page, and the punch guide pop-up they open.</summary>
[TestFixture]
public sealed class CoachSetupViewModelTests
{
    private InMemorySettings _settings = null!;
    private IAppNavigationService _navigation = null!;
    private ExecutionTestRig _rig = null!;
    private Func<Task> _listing = null!;

    [SetUp]
    public void SetUp()
    {
        _settings = new InMemorySettings();
        _navigation = Substitute.For<IAppNavigationService>();
        _rig = new ExecutionTestRig();
        _listing = () => Task.CompletedTask;
    }

    private async Task<IReadOnlyList<VoicePackInfo>> ListAsync()
    {
        await _listing();
        return [new VoicePackInfo("a", "Alex", "en-US"), new VoicePackInfo("b", "Billie", "en-US")];
    }

    private CoachSetupViewModel Create(int pace = 100, FeedbackAdaptationService? adaptation = null)
    {
        var manifests = Substitute.For<IAudioManifestPort>();
        manifests.ListVoicesAsync(Arg.Any<CancellationToken>()).Returns(_ => new ValueTask<IReadOnlyList<VoicePackInfo>>(ListAsync()));
        var style = new VoiceCueStyleService(_settings);
        return new CoachSetupViewModel(
            style, new VoiceSelectionService(_settings, manifests), new VoiceSampleService(_rig.Audio, style, _rig.Registry,
                new CommandSpacingService(_settings), performanceTime: new PerformanceTimeService(_settings), timeProvider: _rig.Clock),
            new CommandSpacingViewModel(new CommandSpacingService(_settings), Substitute.For<IAppLogger>()),
            new VoiceSpeedViewModel(new VoiceSpeedService(_settings), Substitute.For<IAppLogger>()),
            new PerformanceTimeViewModel(new PerformanceTimeService(_settings), Substitute.For<IAppLogger>()), _navigation, _rig.Engine, adaptation ?? AdaptationFixtures.Service(pace), new ActiveWorkoutTexts(), Substitute.For<IAppLogger>());
    }

    [Test]
    public async Task Timing_TracksPaceAndResetRestoresAllThreeFineTuneValuesAndNormalTempo()
    {
        var coach = Create(120);
        coach.ShowCommandSpacing = true;
        await coach.LoadCommand.ExecuteAsync(null);
        coach.CommandSpacing.SliderPosition = 600;
        coach.PerformanceTime.SliderPosition = 150;
        coach.VoiceSpeed.SliderPosition = 125;
        Assert.That(coach.CommandSpacing.PauseDescription, Does.Contain("583"));
        Assert.That(coach.PerformanceTime.MultiplierDescription, Does.Contain("150"));
        Assert.That(coach.VoiceSpeed.SpeedDescription, Does.Contain("125"));
        Assert.That(coach.TempoPercent, Is.Not.EqualTo(120));
        var tempoAfterFineTuning = coach.TempoPercent;
        coach.CommandSpacing.SliderPosition = 0;
        Assert.That(coach.TempoPercent, Is.GreaterThan(tempoAfterFineTuning));
        coach.CommandSpacing.SliderPosition = 600;
        var adaptation = AdaptationFixtures.Service(80);
        coach = Create(80, adaptation);
        coach.ShowCommandSpacing = true;
        await coach.LoadCommand.ExecuteAsync(null);
        var savedPace = (await adaptation.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries.GetAdaptationProfileQuery())).PacePercent;
        var effectivePause = PurePaceLadder.PauseMilliseconds(coach.CommandSpacing.PauseMilliseconds, savedPace);
        Assert.That(coach.CommandSpacing.PauseDescription, Does.Contain(Math.Round(effectivePause).ToString()));
        Assert.That(coach.VoiceSpeed.SpeedDescription, Does.Contain("115"));
        Assert.That(coach.CommandSpacing.PauseMilliseconds, Is.EqualTo(700));
        await coach.ResetTimingCommand.ExecuteAsync(null);
        Assert.That(coach.TempoPercent, Is.EqualTo(100));
        Assert.That(coach.TempoSliderPosition, Is.EqualTo(100));
        Assert.That(coach.PaceText, Is.EqualTo(new ActiveWorkoutTexts().Pace(100)));
        Assert.That((await adaptation.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries.GetAdaptationProfileQuery())).PacePercent,
            Is.EqualTo(PurePaceLadder.NominalPercent));
        var reopened = Create();
        await reopened.LoadCommand.ExecuteAsync(null);
        Assert.That((reopened.CommandSpacing.PauseMilliseconds, reopened.PerformanceTime.MultiplierPercent,
            reopened.VoiceSpeed.SpeedPercent), Is.EqualTo((250, 100, 110)));
    }

    [Test]
    public async Task OverallTempoSlider_UpdatesFineTuneValuesAndPersistsTheStartingPace()
    {
        var adaptation = AdaptationFixtures.Service(100);
        var coach = Create(adaptation: adaptation);
        coach.ShowCommandSpacing = true;
        await coach.LoadCommand.ExecuteAsync(null);
        var tempoChanges = 0;
        coach.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(CoachSetupViewModel.TempoPercent))
            {
                tempoChanges++;
            }
        };

        coach.TempoSliderPosition = 160;
        await coach.SaveTempoCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(tempoChanges, Is.EqualTo(1));
            Assert.That(coach.TempoPercent, Is.InRange(159, 161));
            Assert.That(coach.PerformanceTime.MultiplierPercent, Is.EqualTo(PerformanceTimeMultiplier.DefaultPercent));
            Assert.That(coach.CommandSpacing.PauseMilliseconds, Is.EqualTo(PureCommandSpacing.DefaultMilliseconds));
            Assert.That(coach.VoiceSpeed.SpeedPercent, Is.EqualTo(PureVoiceSpeed.DefaultPercent));
            Assert.That(coach.VoiceSpeed.SpeedDescription, Does.Not.Contain(PureVoiceSpeed.DefaultPercent.ToString()));
            Assert.That(coach.CommandSpacing.PauseDescription, Does.Not.Contain(PureCommandSpacing.DefaultMilliseconds.ToString()));
            Assert.That(coach.CommandSpacing.SliderPosition, Is.LessThan(PureCommandSpacing.DefaultMilliseconds));
            Assert.That(coach.PerformanceTime.SliderPosition, Is.LessThan(PerformanceTimeMultiplier.DefaultPercent));
            Assert.That(coach.VoiceSpeed.SliderPosition, Is.GreaterThan(PureVoiceSpeed.DefaultPercent));
        });
        Assert.That((await adaptation.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries.GetAdaptationProfileQuery())).PacePercent,
            Is.GreaterThan(PurePaceLadder.NominalPercent));
    }

    [Test]
    public async Task FineTuneChangesTempoAndTempoSliderTracksTheReachableRange()
    {
        var coach = Create(50);
        coach.ShowCommandSpacing = true;
        await coach.LoadCommand.ExecuteAsync(null);
        var oldTempo = coach.TempoPercent;
        coach.PerformanceTime.SliderPosition = 50;

        Assert.Multiple(() =>
        {
            Assert.That(coach.PerformanceTime.MultiplierPercent, Is.EqualTo(25));
            Assert.That(coach.PerformanceTime.SliderPosition, Is.EqualTo(50));
            Assert.That(coach.TempoPercent, Is.GreaterThan(oldTempo));
            Assert.That(coach.TempoSliderMinimum, Is.EqualTo(PureWorkoutTempo.MinimumReachablePercent(coach.PerformanceTime.MultiplierPercent,
                coach.CommandSpacing.PauseMilliseconds, coach.VoiceSpeed.SpeedPercent)));
            Assert.That(coach.TempoSliderMaximum, Is.EqualTo(PureWorkoutTempo.MaximumReachablePercent(coach.PerformanceTime.MultiplierPercent,
                coach.CommandSpacing.PauseMilliseconds, coach.VoiceSpeed.SpeedPercent)));
            Assert.That(coach.TempoSliderPosition, Is.EqualTo(coach.TempoPercent));
        });
    }

    [Test]
    public async Task FineTuneSliderRanges_MatchValuesReachableAtTheCurrentPace()
    {
        var coach = Create(50);
        coach.ShowCommandSpacing = true;
        await coach.LoadCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(coach.PerformanceTime.MinimumPercent, Is.EqualTo(50));
            Assert.That(coach.PerformanceTime.MaximumPercent, Is.EqualTo(400));
            Assert.That(coach.CommandSpacing.MinimumMilliseconds, Is.Zero);
            Assert.That(coach.CommandSpacing.MaximumMilliseconds, Is.EqualTo(2000));
            Assert.That(coach.VoiceSpeed.SliderPosition, Is.InRange(coach.VoiceSpeed.MinimumPercent, coach.VoiceSpeed.MaximumPercent));
        });

        coach.PerformanceTime.SliderPosition = 1000;
        coach.CommandSpacing.SliderPosition = 5000;
        coach.VoiceSpeed.SliderPosition = 1000;

        Assert.Multiple(() =>
        {
            Assert.That(coach.PerformanceTime.MultiplierPercent, Is.EqualTo(PerformanceTimeMultiplier.MaximumPercent));
            Assert.That(coach.PerformanceTime.MultiplierDescription, Does.Contain("400"));
            Assert.That(coach.PerformanceTime.MultiplierDescription, Does.Not.Contain("1000"));
            Assert.That(coach.CommandSpacing.PauseMilliseconds, Is.EqualTo(PureCommandSpacing.MaximumMilliseconds));
            Assert.That(coach.CommandSpacing.PauseDescription, Does.Not.Contain("5000"));
            Assert.That(coach.VoiceSpeed.SpeedPercent, Is.EqualTo(PureVoiceSpeed.MaximumPercent));
            Assert.That(coach.VoiceSpeed.SpeedDescription, Does.Not.Contain("1000"));
        });
    }

    [Test]
    public async Task ResetDuringTempoDebounce_CannotBeOverwrittenByThePendingSave()
    {
        var adaptation = AdaptationFixtures.Service(100);
        var coach = Create(adaptation: adaptation);
        coach.ShowCommandSpacing = true;
        await coach.LoadCommand.ExecuteAsync(null);

        coach.TempoSliderPosition = 160;
        await coach.ResetTimingCommand.ExecuteAsync(null);
        await Task.Delay(TimeSpan.FromMilliseconds(300));

        Assert.That((await adaptation.Handle(new Ccw.Sports.BoxingTrainer.Application.Features.Adaptation.Queries.GetAdaptationProfileQuery())).PacePercent,
            Is.EqualTo(PurePaceLadder.NominalPercent));
        Assert.That(coach.TempoPercent, Is.EqualTo(100));
    }


    [Test]
    public async Task Opening_ShowsTheSavedChoicesWithoutWritingThem()
    {
        var sut = Create();

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.That((sut.IsNames, sut.IsNumbers), Is.EqualTo((true, false)));
        Assert.That(sut.VoiceOptions.Select(v => (v.Name, v.IsSelected)), Is.EqualTo(new[] { ("Alex", true), ("Billie", false) }));
        Assert.That(_settings.Values, Is.Empty);
    }

    [Test]
    public void ChoosingNumbersAndBack_StoresEachChoice()
    {
        var sut = Create();

        sut.IsNumbers = true;
        Assert.That(_settings.Values[VoiceCueSettingsKeys.CueStyle], Is.EqualTo("numbers"));
        sut.IsNumbers = false;
        Assert.That(sut.IsNumbers, Is.True, "clearing a choice does not choose the other one by itself");
        sut.IsNames = true;

        Assert.That(_settings.Values[VoiceCueSettingsKeys.CueStyle], Is.EqualTo("names"));
        Assert.That(sut.IsNumbers, Is.False);
    }

    [Test]
    public async Task SelectingAVoice_StoresIt()
    {
        var sut = Create();
        await sut.LoadCommand.ExecuteAsync(null);

        await sut.SelectVoiceCommand.ExecuteAsync(sut.VoiceOptions[1]);

        Assert.That(_settings.Values[VoiceCueSettingsKeys.Voice], Is.EqualTo("b"));
        Assert.That(sut.VoiceOptions.Select(v => v.IsSelected), Is.EqualTo(new[] { false, true }));
    }

    [Test]
    public async Task PickingBackWhileTheFirstVoiceIsBeingSaved_KeepsTheLatestPick()
    {
        var sut = Create();
        await sut.LoadCommand.ExecuteAsync(null);
        var held = new TaskCompletionSource();
        _listing = () => { _listing = () => Task.CompletedTask; return held.Task; };

        var first = sut.SelectVoiceCommand.ExecuteAsync(sut.VoiceOptions[1]);
        var second = sut.SelectVoiceCommand.ExecuteAsync(sut.VoiceOptions[0]);
        held.SetResult();
        await Task.WhenAll(first, second);

        Assert.That(_settings.Values[VoiceCueSettingsKeys.Voice], Is.EqualTo("a"));
        Assert.That(sut.VoiceOptions.Select(v => v.IsSelected), Is.EqualTo(new[] { true, false }));
    }

    [Test]
    public async Task AVoiceThatCannotBeSaved_SelectsTheStoredOneAgainAndSaysSo()
    {
        var sut = Create();
        await sut.LoadCommand.ExecuteAsync(null);
        _listing = () => Task.FromException(new IOException("down"));

        await sut.SelectVoiceCommand.ExecuteAsync(sut.VoiceOptions[1]);

        Assert.That(sut.HasSaveFailed, Is.True);
        Assert.That(sut.VoiceOptions.Select(v => v.IsSelected), Is.EqualTo(new[] { true, false }));
    }

    [Test]
    public async Task VoicesThatCannotBeRead_CanBeLoadedAgain()
    {
        var sut = Create();
        _listing = () => Task.FromException(new IOException("down"));
        await sut.LoadCommand.ExecuteAsync(null);
        var failed = (sut.HasLoadFailed, sut.VoiceOptions.Count, sut.HasSaveFailed);
        _listing = () => Task.CompletedTask;

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.That(failed, Is.EqualTo((true, 0, false)));
        Assert.That((sut.HasLoadFailed, sut.VoiceOptions.Count), Is.EqualTo((false, 2)));
    }

    [Test]
    public async Task PlaySample_SpeaksInTheChosenStyle()
    {
        var sut = Create();
        sut.IsNumbers = true;

        var playing = sut.PlaySampleCommand.ExecuteAsync(null);
        for (var i = 0; i < 2_000 && !playing.IsCompleted; i++)
        {
            await _rig.Pump(TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(10));
        }

        Assert.That(playing.IsCompleted, Is.True, "the short voice sample finishes within 20 seconds of virtual time");
        await playing;

        var call = new[] { "number-1", "number-2", "number-3", "low-kick" };
        Assert.That(_rig.Player.Plays.Select(p => p.Key.Name), Is.EqualTo(call.Concat(call).Append("number-3")));
    }

    [Test]
    public async Task Guide_OpensThePunchGuidePopup()
    {
        await Create().OpenGuideCommand.ExecuteAsync(null);

        await _navigation.Received(1).ShowPunchGuideAsync();
    }

    [Test]
    public async Task PunchGuide_ListsTheSixPunchesInOrderAndCloses()
    {
        var closed = 0;
        var closer = new PopupCloser();
        closer.Attach(() => { closed++; return Task.CompletedTask; });
        var sut = new PunchGuideViewModel(closer, new WorkoutTexts());

        await sut.CloseCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(sut.PunchGuide.Select(p => p.Number), Is.EqualTo(new[] { "1", "2", "3", "4", "5", "6" }));
            Assert.That(sut.PunchGuide.Select(p => p.Name), Has.All.Not.Empty);
            Assert.That(sut.PunchGuide.Select(p => p.Description), Has.All.Not.Empty);
            Assert.That(sut.PunchGuide.Select(p => p.Image), Is.Unique.And.All.StartsWith("punch_").And.All.EndsWith(".png"));
            Assert.That(closed, Is.EqualTo(1));
        });
    }
}
