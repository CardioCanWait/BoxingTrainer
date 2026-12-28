using Ccw.Sports.BoxingTrainer.Application.Features.Audio;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio.AudioTestManifests;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

[TestFixture]
public sealed class AudioInstructionServiceTests
{
    private static readonly TimeSpan Gap = TimeSpan.FromMilliseconds(150);

    private VirtualAudioClock _clock = null!;
    private MockAudioPlayer _player = null!;
    private AudioInstructionService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _clock = new VirtualAudioClock();
        var manifest = Basic();
        _player = new MockAudioPlayer(manifest, _clock);
        var manifests = Substitute.For<IAudioManifestPort>();
        manifests.GetManifestAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(_ => ValueTask.FromResult(manifest));
        _service = new AudioInstructionService(_player, manifests, _clock);
    }

    private Task<AudioCueResult> Enqueue(string[] techniques, AudioCuePriority priority = AudioCuePriority.Normal, TimeSpan? maxDelay = null, CancellationToken ct = default) =>
        _service.Handle(new EnqueueAudioCueCommand(techniques.Select(Technique).ToArray(), priority, maxDelay), ct);

    private Task<TimeSpan?> Estimate(string technique) => _service.Handle(new EstimateCueQuery([Technique(technique)]), CancellationToken.None);

    /// <summary>Plays the jab recording to its end, one cue after another, each taking <paramref name="extraMs"/> longer than recorded.</summary>
    private async Task PlayThrough(int recordings, int extraMs)
    {
        _player.ExtraTime = Ms(extraMs);
        for (var i = 0; i < recordings; i++)
        {
            var cue = Enqueue(["jab"]);
            await _clock.AdvanceAsync(TimeSpan.FromSeconds(5));
            Assert.That((await Done(cue)).Outcome, Is.EqualTo(AudioCueOutcome.Played));
        }
    }

    private static async Task<AudioCueResult> Done(Task<AudioCueResult> task) => await task.WaitAsync(TimeSpan.FromSeconds(5));

    private static TimeSpan Ms(int ms) => TimeSpan.FromMilliseconds(ms);

    [Test]
    public async Task SingleCue_PlaysFragmentsBackToBackInOrder()
    {
        var task = Enqueue(["jab", "cross"]);
        await _clock.AdvanceAsync(Ms(900));
        var result = await Done(task);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(AudioCueOutcome.Played));
            Assert.That(_player.Plays.Select(p => (p.Key.Name, p.Start)), Is.EqualTo(new[] { ("jab", Ms(0)), ("cross", Ms(400)) }));
            Assert.That(_player.Plays.All(p => p.VoiceId == "test-voice"), Is.True);
        });
    }

    [Test]
    public async Task EffectCue_IsSerializedBeforeTheFollowingSpokenCue()
    {
        _player.EffectDuration = PureAudioEffect.Duration(AudioEffectCue.CombinationChange);
        var cue = _service.Handle(new EnqueueAudioCueCommand([Technique("jab")], PlayCombinationChangeEffect: true), CancellationToken.None);
        await _clock.AdvanceAsync(TimeSpan.FromSeconds(2));
        var result = await Done(cue);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(AudioCueOutcome.Played));
            Assert.That(_player.Effects, Has.Count.EqualTo(1));
            Assert.That(_player.Effects[0].Cue, Is.EqualTo(AudioEffectCue.CombinationChange));
            Assert.That(_player.Effects[0].End, Is.LessThanOrEqualTo(_player.Plays.Single().Start));
            Assert.That(_player.OverlapDetected, Is.False);
        });
    }

    [Test]
    public async Task EffectCue_InterruptionFailsTheAnnouncementWithoutStartingSpeech()
    {
        _player.EffectFailure = new AudioInterruptedException("audio focus lost");
        var cue = _service.Handle(new EnqueueAudioCueCommand([Technique("jab")], PlayCombinationChangeEffect: true), CancellationToken.None);
        var result = await Done(cue);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(AudioCueOutcome.Failed));
            Assert.That(_player.Plays, Is.Empty);
            Assert.That(_player.Waiting, Is.Null);
        });
    }

    [Test]
    public void EveryAudioEffect_HasDurationAndBundledAsset()
    {
        var repositoryRoot = new DirectoryInfo(AppContext.BaseDirectory);
        while (repositoryRoot is not null && !Directory.Exists(Path.Combine(repositoryRoot.FullName, "src", "Ccw.Sports.BoxingTrainer.Maui")))
        {
            repositoryRoot = repositoryRoot.Parent;
        }

        Assert.That(repositoryRoot, Is.Not.Null, "the unit test output is nested under the repository root");
        foreach (var effect in Enum.GetValues<AudioEffectCue>())
        {
            var asset = Path.Combine(repositoryRoot!.FullName, "src", "Ccw.Sports.BoxingTrainer.Maui", "Resources", "Raw", PureAudioEffect.FileName(effect));
            Assert.Multiple(() =>
            {
                Assert.That(PureAudioEffect.Duration(effect), Is.GreaterThan(TimeSpan.Zero), effect.ToString());
                Assert.That(File.Exists(asset), Is.True, asset);
            });
        }
    }

    [Test]
    public async Task EffectCue_CancelledDuringPlayback_DoesNotStartTheSpokenCue()
    {
        _player.EffectDuration = PureAudioEffect.Duration(AudioEffectCue.CombinationChange);
        using var cts = new CancellationTokenSource();
        var cue = _service.Handle(new EnqueueAudioCueCommand([Technique("jab")], PlayCombinationChangeEffect: true), cts.Token);
        await ThreadPoolIdle.WaitAsync();
        await _clock.AdvanceAsync(Ms(100));
        Assert.That(_player.Waiting, Is.EqualTo(Technique("jab")), "fragment 0 is prepared while the effect plays");
        await cts.CancelAsync();
        var result = await Done(cue);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(AudioCueOutcome.Cancelled));
            Assert.That(_player.Effects.Single().Cancelled, Is.True);
            Assert.That(_player.Plays, Is.Empty);
            Assert.That(_player.Waiting, Is.Null);
        });
    }

    [Test]
    public async Task FailedEffectCue_DoesNotBlockTheNextSpokenCue()
    {
        _player.EffectFailure = new InvalidOperationException("effect unavailable");
        var cue = _service.Handle(new EnqueueAudioCueCommand([Technique("jab")], PlayCombinationChangeEffect: true), CancellationToken.None);
        await _clock.AdvanceAsync(TimeSpan.FromSeconds(2));
        var result = await Done(cue);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(AudioCueOutcome.Played));
            Assert.That(_player.Plays, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task FragmentGap_SeparatesTheFragmentsOfOneCue()
    {
        var task = _service.Handle(new EnqueueAudioCueCommand([Technique("jab"), Technique("cross")], FragmentGap: Ms(450)), CancellationToken.None);
        for (var i = 0; i < 20 && !task.IsCompleted; i++)
        {
            await _clock.AdvanceAsync(Ms(100));
        }

        Assert.That((await Done(task)).Outcome, Is.EqualTo(AudioCueOutcome.Played));
        Assert.That(_player.Plays.Select(p => p.Start), Is.EqualTo(new[] { Ms(0), Ms(850) }).Within(Ms(100)), "450 ms is added after the first fragment finishes");
    }

    [Test]
    public async Task NextFragment_IsPreparedWhileTheOneBeforeItPlays()
    {
        var task = Enqueue(["jab", "cross"]);
        await ThreadPoolIdle.WaitAsync();

        Assert.That(_player.Prepared.Select(p => (p.Key.Name, p.At)), Is.EqualTo(new[] { ("cross", Ms(0)) }));

        await _clock.AdvanceAsync(Ms(900));
        await Done(task);
        Assert.That(_player.Plays[1].Key, Is.EqualTo(_player.Prepared[0].Key), "the take that was prepared is the take played");
    }

    [Test]
    public async Task ASpedUpCue_IsPlayedFaster_AndTheAddedFragmentPauseRemainsFixed()
    {
        var task = _service.Handle(new EnqueueAudioCueCommand([Technique("jab"), Technique("cross")], FragmentGap: Ms(450), SpeechSpeed: 2), CancellationToken.None);
        for (var i = 0; i < 20 && !task.IsCompleted; i++)
        {
            await _clock.AdvanceAsync(Ms(5 * 20));
        }

        Assert.That((await Done(task)).Outcome, Is.EqualTo(AudioCueOutcome.Played));
        Assert.That(_player.Plays.Select(p => p.Speed), Is.EqualTo(new[] { 2d, 2d }));
        // The jab takes 200 ms, followed by the full 450 ms added pause.
        Assert.That(_player.Plays[1].Start, Is.EqualTo(Ms(650)).Within(Ms(100)));
    }

    [Test]
    public async Task Estimate_OfASpedUpCue_CountsTheShorterRecordings()
    {
        var estimate = await _service.Handle(new EstimateCueQuery([Technique("jab"), Technique("cross")], Ms(450), SpeechSpeed: 2), CancellationToken.None);

        // Half of 400 and 500, the additional 450 ms pause and 350 assumed delay each.
        Assert.That(estimate, Is.EqualTo(Ms(200 + 250 + 450 + 700)));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void ASpeechSpeedThatIsNotPositive_IsRefused(double speed) =>
        Assert.Throws<ArgumentException>(() => _ = _service.Handle(new EnqueueAudioCueCommand([Technique("jab")], SpeechSpeed: speed), CancellationToken.None));

    [TestCase(100, TestName = "CueCancelledWhileAFragmentPlays_LeavesNothingPrepared")]
    [TestCase(500, TestName = "CueCancelledInThePauseBetweenFragments_LeavesNothingPrepared")]
    public async Task CancelledCue_LeavesNothingPrepared(int afterMs)
    {
        using var cancel = new CancellationTokenSource();
        var task = _service.Handle(new EnqueueAudioCueCommand([Technique("jab"), Technique("cross")], FragmentGap: Ms(2000)), cancel.Token);
        await ThreadPoolIdle.WaitAsync();
        await _clock.AdvanceAsync(Ms(afterMs));

        await cancel.CancelAsync();

        Assert.That((await Done(task)).Outcome, Is.EqualTo(AudioCueOutcome.Cancelled));
        Assert.That(_player.Waiting, Is.Null);
    }

    [Test]
    public async Task Estimate_UsesTheLongestTakeAndAddsTheRequestedPause()
    {
        var long_ = new AudioFragmentKey(AudioFragmentCategory.Technique, "cross", take: 1);
        var quiet = new AudioFragmentKey(AudioFragmentCategory.Technique, "cross", take: 2);
        var manifest = new AudioManifest("test-voice", "en-US",
        [
            KeyValuePair.Create(Technique("jab"), new AudioFragmentTiming(Ms(400), Ms(0), Ms(0))),
            KeyValuePair.Create(long_, new AudioFragmentTiming(Ms(600), Ms(200), Ms(0))),
            KeyValuePair.Create(quiet, new AudioFragmentTiming(Ms(550))),
        ]);
        var manifests = Substitute.For<IAudioManifestPort>();
        manifests.GetManifestAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(_ => ValueTask.FromResult(manifest));
        var service = new AudioInstructionService(_player, manifests, _clock);

        var estimate = await service.Handle(new EstimateCueQuery([Technique("jab"), Technique("cross")], Ms(1000)), CancellationToken.None);

        // 400 + 600 (the longest take) + the additional 1000 ms pause + 350 assumed delay each.
        Assert.That(estimate, Is.EqualTo(Ms(400 + 600 + 1000 + 700)));
    }

    [Test]
    public async Task StartCondition_ThatNoLongerHoldsWhenTheCueGetsItsTurn_DropsTheCue()
    {
        var allowed = true;
        var first = Enqueue(["jab"]);
        var second = _service.Handle(new EnqueueAudioCueCommand([Technique("cross")], StartCondition: () => allowed), CancellationToken.None);
        allowed = false;
        for (var i = 0; i < 20 && !second.IsCompleted; i++)
        {
            await _clock.AdvanceAsync(Ms(100));
        }

        Assert.That((await Done(second)).Outcome, Is.EqualTo(AudioCueOutcome.Dropped));
        Assert.That((await Done(first)).Outcome, Is.EqualTo(AudioCueOutcome.Played));
        Assert.That(_player.Plays.Select(p => p.Key.Name), Is.EqualTo(new[] { "jab" }));
    }

    [Test]
    public async Task Handle_InvokesStartAndFragmentCallbacksInlineWhenAnIdleCueStartsSynchronously()
    {
        var handleReturned = false;
        var conditionRan = false;
        var fragmentStarted = false;

        var task = _service.Handle(new EnqueueAudioCueCommand(
            [Technique("jab")],
            StartCondition: () =>
            {
                Assert.That(handleReturned, Is.False);
                conditionRan = true;
                return true;
            },
            FragmentStarted: _ =>
            {
                Assert.That(handleReturned, Is.False);
                fragmentStarted = true;
            }), CancellationToken.None);
        handleReturned = true;

        Assert.Multiple(() =>
        {
            Assert.That(conditionRan, Is.True);
            Assert.That(fragmentStarted, Is.True);
        });

        await _clock.AdvanceAsync(TimeSpan.FromSeconds(5));
        Assert.That((await Done(task)).Outcome, Is.EqualTo(AudioCueOutcome.Played));
    }

    [Test]
    public async Task FragmentStarted_ForAQueuedCueRunsAfterHandleReturns()
    {
        var first = Enqueue(["jab"]);
        var handleReturned = false;
        var fragmentStarted = false;
        var second = _service.Handle(new EnqueueAudioCueCommand([Technique("cross")], FragmentStarted: _ =>
        {
            Assert.That(handleReturned, Is.True);
            fragmentStarted = true;
        }), CancellationToken.None);
        handleReturned = true;

        Assert.That(fragmentStarted, Is.False, "the second cue is still waiting behind the current cue");
        await _clock.AdvanceAsync(TimeSpan.FromSeconds(5));
        Assert.That((await Done(first)).Outcome, Is.EqualTo(AudioCueOutcome.Played));
        Assert.That((await Done(second)).Outcome, Is.EqualTo(AudioCueOutcome.Played));
        Assert.That(fragmentStarted, Is.True);
    }

    [Test]
    public void NegativeFragmentGap_IsRefused() =>
        Assert.Throws<ArgumentException>(() => _ = _service.Handle(new EnqueueAudioCueCommand([Technique("jab")], FragmentGap: Ms(-1)), CancellationToken.None));

    [Test]
    public async Task EstimateCue_BeforeAnythingWasMeasured_AddsRecordingLengthsGapsAndTheAssumedDelayOfEachRecording() =>
        Assert.That(await _service.Handle(new EstimateCueQuery([Technique("jab"), Technique("cross"), Technique("jab")], Ms(450)), CancellationToken.None), Is.EqualTo(Ms(3250)));

    [Test]
    public async Task EstimateCue_AfterThreeRecordings_AllowsTheirMeasuredDelay()
    {
        await PlayThrough(recordings: 3, extraMs: 200);

        Assert.That(await Estimate("cross"), Is.EqualTo(Ms(700)));
    }

    [Test]
    public async Task EstimateCue_WithFewerThanThreeMeasurements_KeepsTheAssumedDelay()
    {
        await PlayThrough(recordings: 2, extraMs: 200);

        Assert.That(await Estimate("cross"), Is.EqualTo(Ms(850)));
    }

    [Test]
    public async Task EstimateCue_FollowsOnlyTheLastTwentyMeasurements()
    {
        await PlayThrough(recordings: 20, extraMs: 800);
        await PlayThrough(recordings: 11, extraMs: 100);

        Assert.That(await Estimate("jab"), Is.EqualTo(Ms(500)));
    }

    [Test]
    public async Task EstimateCue_IgnoresRecordingsThatWereCutOff()
    {
        for (var i = 0; i < 3; i++)
        {
            using var stop = new CancellationTokenSource();
            var cue = Enqueue(["jab"], ct: stop.Token);
            await _clock.AdvanceAsync(Ms(250));
            await stop.CancelAsync();
            Assert.That((await Done(cue)).Outcome, Is.EqualTo(AudioCueOutcome.Cancelled));
        }

        Assert.That(_player.Plays.Count(p => p.Cancelled), Is.EqualTo(3));
        Assert.That(await Estimate("jab"), Is.EqualTo(Ms(750)));
    }

    [Test]
    public async Task EstimateCue_WithAMissingRecording_IsUnknown() =>
        Assert.That(await _service.Handle(new EstimateCueQuery([Technique("jab"), Technique("burpee")], Ms(450)), CancellationToken.None), Is.Null);

    [Test]
    public async Task ConcurrentCues_NeverOverlap_AndAreSeparatedByGap()
    {
        var first = Enqueue(["jab"]);
        var second = Enqueue(["cross"]);
        var third = Enqueue(["hook"]);

        await _clock.AdvanceAsync(TimeSpan.FromSeconds(5));
        await Task.WhenAll(first, second, third).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(_player.OverlapDetected, Is.False);
            Assert.That(_player.Plays.Select(p => p.Key.Name), Is.EqualTo(new[] { "jab", "cross", "hook" }));
            Assert.That(_player.Plays[1].Start - _player.Plays[0].End!.Value, Is.EqualTo(Gap));
            Assert.That(_player.Plays[2].Start - _player.Plays[1].End!.Value, Is.EqualTo(Gap));
        });
    }

    [Test]
    public async Task LaterCue_AfterIdle_StartsImmediately()
    {
        var first = Enqueue(["jab"]);
        await _clock.AdvanceAsync(Ms(400));
        await Done(first);
        await _clock.AdvanceAsync(TimeSpan.FromSeconds(10));

        var second = Enqueue(["cross"]);
        var startedAt = _player.Plays[^1].Start;
        await _clock.AdvanceAsync(Ms(500));
        await Done(second);

        Assert.That(startedAt, Is.EqualTo(Ms(10400)));
    }

    [Test]
    public async Task HigherPriority_JumpsAheadOfQueuedCues_ButNotOfPlayingOne()
    {
        var playing = Enqueue(["jab"]);
        var low = Enqueue(["cross"], AudioCuePriority.Low);
        var high = Enqueue(["hook"], AudioCuePriority.High);
        var normal = Enqueue(["cross"]);

        await _clock.AdvanceAsync(TimeSpan.FromSeconds(10));
        await Task.WhenAll(playing, low, high, normal).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(_player.Plays.Select(p => p.Key.Name), Is.EqualTo(new[] { "jab", "hook", "cross", "cross" }));
    }

    [Test]
    public async Task SamePriority_IsFirstInFirstOut()
    {
        var a = Enqueue(["jab"]);
        var b = Enqueue(["hook"]);
        var c = Enqueue(["cross"]);

        await _clock.AdvanceAsync(TimeSpan.FromSeconds(10));
        await Task.WhenAll(a, b, c).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(_player.Plays.Select(p => p.Key.Name), Is.EqualTo(new[] { "jab", "hook", "cross" }));
    }

    [Test]
    public async Task StaleCue_IsDropped_AndNeverPlayed()
    {
        var blocker = Enqueue(["hook"]); // 600 ms
        var stale = Enqueue(["jab"], maxDelay: Ms(300));
        var patient = Enqueue(["cross"], maxDelay: Ms(5000));

        await _clock.AdvanceAsync(TimeSpan.FromSeconds(10));
        var results = await Task.WhenAll(blocker, stale, patient).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(results.Select(r => r.Outcome), Is.EqualTo(new[] { AudioCueOutcome.Played, AudioCueOutcome.Dropped, AudioCueOutcome.Played }));
            Assert.That(_player.Plays.Select(p => p.Key.Name), Is.EqualTo(new[] { "hook", "cross" }));
        });
    }

    [Test]
    public async Task DroppedCue_DoesNotAddAnotherGapBeforeTheNextCue()
    {
        var blocker = Enqueue(["hook"]); // ends at 600 ms, next cue considered at 750 ms
        var stale = Enqueue(["jab"], maxDelay: Ms(100));
        var fresh = Enqueue(["cross"]);

        await _clock.AdvanceAsync(TimeSpan.FromSeconds(10));
        await Task.WhenAll(blocker, stale, fresh).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(_player.Plays.Single(p => p.Key.Name == "cross").Start, Is.EqualTo(Ms(750)));
    }

    [Test]
    public async Task UnspeakableCue_DoesNotAddAnotherGapBeforeTheNextCue()
    {
        var first = Enqueue(["jab"]); // ends at 400 ms
        var unspeakable = Enqueue(["uppercut"]);
        var next = Enqueue(["cross"]);

        await _clock.AdvanceAsync(TimeSpan.FromSeconds(10));
        await Task.WhenAll(first, unspeakable, next).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(_player.Plays.Single(p => p.Key.Name == "cross").Start, Is.EqualTo(Ms(550)));
    }

    [Test]
    public async Task CueWithinMaxDelay_IsPlayed()
    {
        var blocker = Enqueue(["jab"]); // 400 ms + 150 ms gap = starts at 550 ms
        var fresh = Enqueue(["cross"], maxDelay: Ms(600));

        await _clock.AdvanceAsync(TimeSpan.FromSeconds(10));
        var results = await Task.WhenAll(blocker, fresh).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(results[1].Outcome, Is.EqualTo(AudioCueOutcome.Played));
    }

    [Test]
    public async Task CancelPending_DiscardsWaitingCues_AndLetsCurrentFinish()
    {
        var current = Enqueue(["jab"]);
        var waiting1 = Enqueue(["cross"]);
        var waiting2 = Enqueue(["hook"]);

        _service.Handle(new CancelPendingAudioCommand());
        await _clock.AdvanceAsync(TimeSpan.FromSeconds(5));
        var results = await Task.WhenAll(current, waiting1, waiting2).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(results.Select(r => r.Outcome), Is.EqualTo(new[] { AudioCueOutcome.Played, AudioCueOutcome.Cancelled, AudioCueOutcome.Cancelled }));
            Assert.That(_player.Plays.Select(p => p.Key.Name), Is.EqualTo(new[] { "jab" }));
        });
    }

    [Test]
    public async Task CancelPending_WithStopCurrent_StopsPlayback()
    {
        var current = Enqueue(["jab"]);
        await _clock.AdvanceAsync(Ms(100));

        _service.Handle(new CancelPendingAudioCommand(StopCurrent: true));
        var result = await Done(current);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(AudioCueOutcome.Cancelled));
            Assert.That(_player.Plays.Single().Cancelled, Is.True);
            Assert.That(_player.ActivePlays, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task AfterCancelAll_NewCuesStillPlay()
    {
        var old = Enqueue(["jab"]);
        _service.Handle(new CancelPendingAudioCommand(StopCurrent: true));
        await Done(old);

        var next = Enqueue(["cross"]);
        await _clock.AdvanceAsync(TimeSpan.FromSeconds(5));
        var result = await Done(next);

        Assert.That(result.Outcome, Is.EqualTo(AudioCueOutcome.Played));
    }

    [Test]
    public async Task CallerCancellation_RemovesQueuedCue()
    {
        using var cts = new CancellationTokenSource();
        var first = Enqueue(["jab"]);
        var queued = Enqueue(["cross"], ct: cts.Token);

        cts.Cancel();
        var queuedResult = await Done(queued);
        await _clock.AdvanceAsync(TimeSpan.FromSeconds(5));
        await Done(first);

        Assert.Multiple(() =>
        {
            Assert.That(queuedResult.Outcome, Is.EqualTo(AudioCueOutcome.Cancelled));
            Assert.That(_player.Plays.Select(p => p.Key.Name), Is.EqualTo(new[] { "jab" }));
        });
    }

    [Test]
    public async Task CallerCancellation_StopsPlayingCue()
    {
        using var cts = new CancellationTokenSource();
        var task = Enqueue(["jab"], ct: cts.Token);

        cts.Cancel();
        var result = await Done(task);

        Assert.That(result.Outcome, Is.EqualTo(AudioCueOutcome.Cancelled));
    }

    [Test]
    public async Task AlreadyCancelledToken_IsCancelledWithoutPlaying()
    {
        var result = await Done(Enqueue(["jab"], ct: new CancellationToken(true)));

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(AudioCueOutcome.Cancelled));
            Assert.That(_player.Plays, Is.Empty);
        });
    }

    [Test]
    public async Task MissingFragments_ReportedUnspeakable_AndNothingPlays()
    {
        var task = Enqueue(["jab", "uppercut", "kick", "uppercut"]);
        var result = await Done(task);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(AudioCueOutcome.Unspeakable));
            Assert.That(result.MissingFragments, Is.EqualTo(new[] { Technique("uppercut"), Technique("kick") }));
            Assert.That(_player.Plays, Is.Empty);
        });
    }

    [Test]
    public async Task PlayerFailure_IsReported_AndNextCueStillPlays()
    {
        var player = Substitute.For<IAudioPlayerPort>();
        var calls = 0;
        player.PlayAsync(Arg.Any<AudioManifest>(), Arg.Any<AudioFragmentKey>(), Arg.Any<double>(), Arg.Any<CancellationToken>())
            .Returns(_ => ++calls == 1 ? Task.FromException(new InvalidOperationException("device lost")) : Task.CompletedTask);
        var manifests = Substitute.For<IAudioManifestPort>();
        manifests.GetManifestAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(_ => ValueTask.FromResult(Basic()));
        var service = new AudioInstructionService(player, manifests, _clock);

        var first = service.Handle(new EnqueueAudioCueCommand([Technique("jab")]), CancellationToken.None);
        var second = service.Handle(new EnqueueAudioCueCommand([Technique("cross")]), CancellationToken.None);
        await _clock.AdvanceAsync(TimeSpan.FromSeconds(1));
        var results = await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(results[0].Outcome, Is.EqualTo(AudioCueOutcome.Failed));
            Assert.That(results[0].FailureMessage, Is.EqualTo("device lost"));
            Assert.That(results[1].Outcome, Is.EqualTo(AudioCueOutcome.Played));
        });
    }

    [Test]
    public async Task EachCue_UsesCurrentManifestAndItsVoiceForEveryFragment()
    {
        var packA = new AudioManifest("voice-a", "en-US", Basic().Keys.Select(k => KeyValuePair.Create(k, Timing())));
        var packB = new AudioManifest("voice-b", "pl-PL", Basic().Keys.Select(k => KeyValuePair.Create(k, Timing())));
        var current = packA;
        var manifests = Substitute.For<IAudioManifestPort>();
        manifests.GetManifestAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(_ => ValueTask.FromResult(current));
        var voices = new List<string>();
        var player = Substitute.For<IAudioPlayerPort>();
        player.PlayAsync(Arg.Do<AudioManifest>(manifest => voices.Add(manifest.VoiceId)), Arg.Any<AudioFragmentKey>(), Arg.Any<double>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var service = new AudioInstructionService(player, manifests, _clock);

        await Done(service.Handle(new EnqueueAudioCueCommand([Technique("jab"), Technique("cross")]), CancellationToken.None));
        current = packB;
        await _clock.AdvanceAsync(Gap);
        await Done(service.Handle(new EnqueueAudioCueCommand([Technique("jab"), Technique("cross")]), CancellationToken.None));

        Assert.That(voices, Is.EqualTo(new[] { "voice-a", "voice-a", "voice-b", "voice-b" }));
    }

    private (AudioInstructionService Service, TaskCompletionSource<AudioManifest> ManifestGate) ServiceWithSlowManifest()
    {
        var gate = new TaskCompletionSource<AudioManifest>(TaskCreationOptions.RunContinuationsAsynchronously);
        var manifests = Substitute.For<IAudioManifestPort>();
        manifests.GetManifestAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(_ => new ValueTask<AudioManifest>(gate.Task));
        return (new AudioInstructionService(_player, manifests, _clock), gate);
    }

    [Test]
    public async Task CueThatGoesStaleDuringManifestLookup_IsDroppedWithoutPlaying()
    {
        var (service, gate) = ServiceWithSlowManifest();
        var task = service.Handle(new EnqueueAudioCueCommand([Technique("jab")], MaxStartDelay: Ms(100)), CancellationToken.None);

        await _clock.AdvanceAsync(Ms(200));
        gate.SetResult(Basic());
        var result = await Done(task);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(AudioCueOutcome.Dropped));
            Assert.That(_player.Plays, Is.Empty);
        });
    }

    [Test]
    public async Task CueCancelledDuringManifestLookup_IsCancelledNotDroppedEvenIfStale()
    {
        var (service, gate) = ServiceWithSlowManifest();
        using var cts = new CancellationTokenSource();
        var task = service.Handle(new EnqueueAudioCueCommand([Technique("jab")], MaxStartDelay: Ms(100)), cts.Token);

        await _clock.AdvanceAsync(Ms(200));
        cts.Cancel();
        gate.SetResult(Basic());
        var result = await Done(task);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(AudioCueOutcome.Cancelled));
            Assert.That(_player.Plays, Is.Empty);
        });
    }

    [Test]
    public async Task StopRequestedWhileFragmentFinishes_DoesNotStartNextFragment()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var player = Substitute.For<IAudioPlayerPort>();
        player.PlayAsync(Arg.Any<AudioManifest>(), Arg.Any<AudioFragmentKey>(), Arg.Any<double>(), Arg.Any<CancellationToken>()).Returns(_ => gate.Task);
        var manifests = Substitute.For<IAudioManifestPort>();
        manifests.GetManifestAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(_ => ValueTask.FromResult(Basic()));
        var service = new AudioInstructionService(player, manifests, _clock);
        var task = service.Handle(new EnqueueAudioCueCommand([Technique("jab"), Technique("cross")]), CancellationToken.None);

        service.Handle(new CancelPendingAudioCommand(StopCurrent: true));
        gate.SetResult(); // the player ignores the stop and finishes its fragment anyway
        var result = await Done(task);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(AudioCueOutcome.Cancelled));
            _ = player.Received(1).PlayAsync(Arg.Any<AudioManifest>(), Arg.Any<AudioFragmentKey>(), Arg.Any<double>(), Arg.Any<CancellationToken>());
        });
    }

    [Test]
    public async Task StopCurrentRepeatedlyWhileCuesComplete_NeverOverlapsOrThrows()
    {
        for (var i = 0; i < 50; i++)
        {
            var task = Enqueue(["jab"]);
            await _clock.AdvanceAsync(Ms(399));
            _service.Handle(new CancelPendingAudioCommand(StopCurrent: true));
            await _clock.AdvanceAsync(Ms(1));
            await Done(task);
            await _clock.AdvanceAsync(Gap);
        }

        Assert.That(_player.OverlapDetected, Is.False);
    }

    [Test]
    public void InvalidCommands_Throw()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => _service.Handle(new EnqueueAudioCueCommand([]), CancellationToken.None));
            Assert.Throws<ArgumentException>(() => _service.Handle(new EnqueueAudioCueCommand([Technique("jab")], (AudioCuePriority)9), CancellationToken.None));
            Assert.Throws<ArgumentException>(() => _service.Handle(new EnqueueAudioCueCommand([Technique("jab")], MaxStartDelay: Ms(-1)), CancellationToken.None));
        });
    }

    private static AudioFragmentTiming Timing() => new(Ms(300), Ms(20), Ms(20));
}
