using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>The chosen coach voice is stored, survives its removal from the app and can be sampled.</summary>
[TestFixture]
public sealed class VoiceSelectionTests
{
    private ExecutionTestRig _sampleRig = null!;
    private VoiceSpeedService _sampleVoiceSpeed = null!;
    private CommandSpacingService _sampleSpacing = null!;
    private VoiceSampleService _pausedSample = null!;

    private static async Task PumpSample(ExecutionTestRig rig, Task sample)
    {
        for (var i = 0; i < 400 && !sample.IsCompleted; i++)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));
        }

        Assert.That(sample.IsCompleted, Is.True, "the short voice sample finishes within 20 seconds of virtual time");
        await sample;
    }

    [SetUp]
    public void SetUpPausedSample()
    {
        var settings = new InMemorySettings();
        settings.Values[VoiceCueSettingsKeys.Voice] = "test-voice";
        _sampleVoiceSpeed = new VoiceSpeedService(settings);
        _sampleVoiceSpeed.Handle(new SaveVoiceSpeedCommand(135));
        _sampleSpacing = new CommandSpacingService(settings);
        _sampleRig = ExecutionTestRig.WithVoiceSettings(_sampleSpacing, _sampleVoiceSpeed, settings);
        _pausedSample = new VoiceSampleService(_sampleRig.Audio, new VoiceCueStyleService(new InMemorySettings()), _sampleRig.Registry,
            _sampleSpacing, _sampleVoiceSpeed, timeProvider: _sampleRig.Clock);
    }

    private static IAudioManifestPort TwoVoices()
    {
        var manifests = Substitute.For<IAudioManifestPort>();
        manifests.ListVoicesAsync(Arg.Any<CancellationToken>()).Returns(_ => ValueTask.FromResult<IReadOnlyList<VoicePackInfo>>(
            [new VoicePackInfo("a", "Alex", "en-US"), new VoicePackInfo("b", "Billie", "en-US")]));
        return manifests;
    }

    [Test]
    public async Task NothingChosen_UsesTheFirstVoice()
    {
        var service = new VoiceSelectionService(new InMemorySettings(), TwoVoices());

        var choices = await service.Handle(new GetVoicesQuery());

        Assert.That((choices.Voices.Count, choices.SelectedVoiceId, service.SelectedVoiceId), Is.EqualTo((2, "a", (string?)null)));
    }

    [Test]
    public async Task AChosenVoice_IsStoredAndShown()
    {
        var settings = new InMemorySettings();
        var service = new VoiceSelectionService(settings, TwoVoices());

        await service.Handle(new SelectVoiceCommand("b"));

        Assert.That((await service.Handle(new GetVoicesQuery())).SelectedVoiceId, Is.EqualTo("b"));
        Assert.That(settings.Values[VoiceCueSettingsKeys.Voice], Is.EqualTo("b"));
    }

    [Test]
    public async Task AStoredVoiceNoLongerAvailable_ShowsTheFirstOne()
    {
        var settings = new InMemorySettings();
        settings.Values[VoiceCueSettingsKeys.Voice] = "gone";

        var choices = await new VoiceSelectionService(settings, TwoVoices()).Handle(new GetVoicesQuery());

        Assert.That(choices.SelectedVoiceId, Is.EqualTo("a"));
    }

    [Test]
    public void AnUnknownVoice_CannotBeChosen() =>
        Assert.ThrowsAsync<ArgumentException>(() => new VoiceSelectionService(new InMemorySettings(), TwoVoices()).Handle(new SelectVoiceCommand("c")));

    [Test]
    public async Task Instructions_AskForTheChosenVoice()
    {
        var settings = new InMemorySettings();
        settings.Values[VoiceCueSettingsKeys.Voice] = "b";
        var manifests = TwoVoices();
        manifests.GetManifestAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(new AudioManifest("b", "en-US", [])));
        var clock = new VirtualAudioClock();
        var audio = new AudioInstructionService(new MockAudioPlayer(new AudioManifest("b", "en-US", []), clock), manifests, clock, new VoiceSelectionService(settings, manifests));

        await audio.Handle(new EstimateCueQuery([new AudioFragmentKey(AudioFragmentCategory.Technique, "jab")]), CancellationToken.None);

        await manifests.Received().GetManifestAsync("b", Arg.Any<CancellationToken>());
    }

    [TestCase(TechniqueCueStyle.Names, new[] { "jab", "cross", "hook", "low-kick" })]
    [TestCase(TechniqueCueStyle.Numbers, new[] { "number-1", "number-2", "number-3", "low-kick" })]
    public async Task Sample_SpeaksFourStrikesInTheSavedStyle(TechniqueCueStyle cueStyle, string[] expected)
    {
        var style = new VoiceCueStyleService(new InMemorySettings());
        style.Handle(new SaveVoiceCueStyleCommand(cueStyle));
        var rig = new ExecutionTestRig();
        var sample = new VoiceSampleService(rig.Audio, style, rig.Registry, new CommandSpacingService(new InMemorySettings()), timeProvider: rig.Clock);

        var playing = sample.Handle(new PlayVoiceSampleCommand());
        await PumpSample(rig, playing);

        Assert.That(rig.Player.Plays.Select(p => p.Key.Name), Is.EqualTo(expected.Concat(expected)));
        var firstLowKick = rig.Plays("low-kick").First();
        var secondJab = rig.Plays(expected[0]).Skip(1).First();
        var expectedPerformanceWait = PureCommandSchedule.CombinationPerformWait(PureVoiceSample.Techniques,
            SkillLevel.Intermediate, PerformanceTimeMultiplier.DefaultPercent, 100);
        Assert.That(secondJab.Start - firstLowKick.End!.Value, Is.EqualTo(expectedPerformanceWait).Within(TimeSpan.FromMilliseconds(100)));
    }

    [Test]
    public async Task Sample_UsesTheSavedCommandSpacing()
    {
        var settings = new InMemorySettings();
        var spacing = new CommandSpacingService(settings);
        spacing.Handle(new SaveCommandSpacingCommand(250));
        var rig = new ExecutionTestRig();
        var sample = new VoiceSampleService(rig.Audio, new VoiceCueStyleService(new InMemorySettings()), rig.Registry, spacing, timeProvider: rig.Clock);

        var playing = sample.Handle(new PlayVoiceSampleCommand());
        await PumpSample(rig, playing);

        var jab = rig.Plays("jab").First();
        var cross = rig.Plays("cross").First();
        Assert.That(cross.Start - jab.End!.Value, Is.EqualTo(TimeSpan.FromMilliseconds(250)).Within(TimeSpan.FromMilliseconds(60)));
    }

    [Test]
    public async Task SampleWithMissingCue_DoesNotStartOrRepeatTheCombination()
    {
        var rig = new ExecutionTestRig("jab");
        var sample = new VoiceSampleService(rig.Audio, new VoiceCueStyleService(new InMemorySettings()), rig.Registry,
            new CommandSpacingService(new InMemorySettings()), timeProvider: rig.Clock);

        var playback = sample.Handle(new PlayVoiceSampleCommand());
        await ExecutionTestRig.Settle();
        await playback.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.That(rig.Player.Plays, Is.Empty);
    }

    [Test]
    public async Task Sample_IsNotPlayedWhileAWorkoutRuns()
    {
        var rig = new ExecutionTestRig();
        var sample = new VoiceSampleService(rig.Audio, new VoiceCueStyleService(new InMemorySettings()), rig.Registry,
            new CommandSpacingService(new InMemorySettings()), timeProvider: rig.Clock);
        using var cancel = new CancellationTokenSource();
        var run = rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.Drill("d", DrillExecutionMode.TimedSelfPacedRepetition, 20))])), cancel.Token);
        await rig.Pump(TimeSpan.FromSeconds(1));

        var playing = sample.Handle(new PlayVoiceSampleCommand());

        Assert.That(playing.IsCompletedSuccessfully, Is.True);
        await cancel.CancelAsync();
        await rig.PumpUntilDone(run, TimeSpan.FromMinutes(1));
    }

    [Test]
    public async Task Sample_PlaysWhilePausedAndIsStoppedBeforeTheWorkoutResumesAudio()
    {
        var run = _sampleRig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.Drill("d", DrillExecutionMode.TimedSelfPacedRepetition, 20))])));
        await _sampleRig.Pump(TimeSpan.FromSeconds(1));
        Assert.That(_sampleRig.Control.Handle(new PauseWorkoutCommand()), Is.True);

        var sampleStart = _sampleRig.Player.Plays.Count;
        var samplePlayback = _pausedSample.Handle(new PlayVoiceSampleCommand());
        for (var i = 0; i < 10 && _sampleRig.Player.Plays.Count == sampleStart; i++)
        {
            await _sampleRig.Pump(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));
        }

        var selectedVoicePlayback = _sampleRig.Player.Plays.Skip(sampleStart).ToArray();
        Assert.That(_sampleRig.Control.Handle(new ResumeWorkoutCommand()), Is.True);
        await samplePlayback;
        await _sampleRig.PumpUntilDone(run, TimeSpan.FromMinutes(1));

        Assert.Multiple(() =>
        {
            Assert.That(_sampleRig.Voices?.SelectedVoiceId, Is.EqualTo("test-voice"));
            Assert.That(selectedVoicePlayback, Is.Not.Empty);
            Assert.That(selectedVoicePlayback.All(play => play.VoiceId == "test-voice" && play.Speed == PureSpeechSpeed.Commands(100, 135)), Is.True,
                "the sample uses the saved voice and speed while the run is paused");
            Assert.That(_sampleRig.Plays("jab").Any(play => play.Cancelled), Is.True, "resume cancels the paused-screen sample");
            Assert.That(_sampleRig.Player.OverlapDetected, Is.False, "the sample never overlaps a workout cue");
        });
    }

    [Test]
    public async Task Sample_DoesNotCutOffTheClosingAnnouncement()
    {
        var rig = new ExecutionTestRig();
        var sample = new VoiceSampleService(rig.Audio, new VoiceCueStyleService(new InMemorySettings()), rig.Registry,
            new CommandSpacingService(new InMemorySettings()), timeProvider: rig.Clock);
        var run = rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 5, 0, WorkoutPlanFixtures.Drill("d", DrillExecutionMode.TimedSelfPacedRepetition, 5))])));
        for (var i = 0; i < 600 && rig.Engine.Snapshot?.State != WorkoutExecutionState.Completed; i++)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(100));
        }

        Assert.That(run.IsCompleted, Is.False, "the closing announcement is still playing");
        // The drill announced its own moves earlier; the sample must not add to them.
        var announced = rig.Plays("jab").Count();
        var playing = sample.Handle(new PlayVoiceSampleCommand());

        Assert.That(playing.IsCompletedSuccessfully, Is.True);
        await rig.PumpUntilDone(run, TimeSpan.FromMinutes(1));
        Assert.That(rig.Plays("jab").Count(), Is.EqualTo(announced));
    }
}

/// <summary>Checks sample replacement while the voice sample waits for the athlete to perform the combination.</summary>
[TestFixture]
public sealed class VoiceSampleReplacementTests
{
    [Test]
    public async Task ReplacingASampleDuringItsPerformanceWait_CancelsCleanly()
    {
        var rig = new ExecutionTestRig();
        var sample = new VoiceSampleService(rig.Audio, new VoiceCueStyleService(new InMemorySettings()), rig.Registry,
            new CommandSpacingService(new InMemorySettings()), timeProvider: rig.Clock);
        var first = sample.Handle(new PlayVoiceSampleCommand());
        while (rig.Plays("low-kick").Count() == 0 || rig.Plays("low-kick").Last().End is null)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));
        }

        await rig.Pump(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));
        var replacement = sample.Handle(new PlayVoiceSampleCommand());
        var both = Task.WhenAll(first, replacement);
        for (var i = 0; i < 400 && !both.IsCompleted; i++)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));
        }

        Assert.That(both.IsCompletedSuccessfully, Is.True);
        await both;
    }
}
