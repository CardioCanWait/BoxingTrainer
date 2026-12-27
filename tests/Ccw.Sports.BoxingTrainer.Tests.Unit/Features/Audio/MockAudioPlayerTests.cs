using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio.AudioTestManifests;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

[TestFixture]
public sealed class MockAudioPlayerTests
{
    [Test]
    public void PlayAsync_CompletesOnlyWhenVirtualTimeReachesDuration()
    {
        var clock = new VirtualAudioClock();
        var manifest = Basic();
        var player = new MockAudioPlayer(manifest, clock);

        var task = player.PlayAsync(manifest, Technique("jab"), 1, CancellationToken.None);
        clock.Advance(TimeSpan.FromMilliseconds(399));
        var before = task.IsCompleted;
        clock.Advance(TimeSpan.FromMilliseconds(1));

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.False);
            Assert.That(task.IsCompletedSuccessfully, Is.True);
            Assert.That(player.Plays.Single().Start, Is.EqualTo(TimeSpan.Zero));
            Assert.That(player.Plays.Single().End, Is.EqualTo(TimeSpan.FromMilliseconds(400)));
            Assert.That(player.OverlapDetected, Is.False);
        });
    }

    [Test]
    public void PlayAsync_TwoAtOnce_FlagsOverlap()
    {
        var clock = new VirtualAudioClock();
        var manifest = Basic();
        var player = new MockAudioPlayer(manifest, clock);

        _ = player.PlayAsync(manifest, Technique("jab"), 1, CancellationToken.None);
        _ = player.PlayAsync(manifest, Technique("cross"), 1, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(player.OverlapDetected, Is.True);
            Assert.That(player.ActivePlays, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task PlayAsync_Cancelled_MarksPlayAndStopsActive()
    {
        var clock = new VirtualAudioClock();
        var manifest = Basic();
        var player = new MockAudioPlayer(manifest, clock);
        using var cts = new CancellationTokenSource();

        var task = player.PlayAsync(manifest, Technique("jab"), 1, cts.Token);
        await cts.CancelAsync();
        await ThreadPoolIdle.WaitAsync();

        Assert.Multiple(() =>
        {
            Assert.That(task.IsCanceled, Is.True);
            Assert.That(player.Plays.Single().Cancelled, Is.True);
            Assert.That(player.Plays.Single().End, Is.Null);
            Assert.That(player.ActivePlays, Is.EqualTo(0));
        });
    }

    [Test]
    public void PlayAsync_UnknownFragment_Fails()
    {
        var manifest = Basic();
        var player = new MockAudioPlayer(manifest, new VirtualAudioClock());

        Assert.ThrowsAsync<InvalidOperationException>(() => player.PlayAsync(manifest, Technique("nope"), 1, CancellationToken.None));
    }

    [Test]
    public void PlayAsync_OtherVoicePack_Fails()
    {
        var player = new MockAudioPlayer(Basic(), new VirtualAudioClock());

        var other = new AudioManifest("other-voice", "en-US", Basic().Keys.Select(k => KeyValuePair.Create(k, new AudioFragmentTiming(TimeSpan.FromMilliseconds(1)))));
        Assert.ThrowsAsync<InvalidOperationException>(() => player.PlayAsync(other, Technique("jab"), 1, CancellationToken.None));
    }

    [Test]
    public void Clock_ElapsedTimeFollowsAdvance()
    {
        var clock = new VirtualAudioClock();
        var start = clock.GetTimestamp();

        var firedTimers = clock.Advance(TimeSpan.FromMinutes(5));

        Assert.Multiple(() =>
        {
            Assert.That(firedTimers, Is.Zero);
            Assert.That(clock.GetElapsedTime(start), Is.EqualTo(TimeSpan.FromMinutes(5)));
            Assert.That(clock.GetUtcNow() - new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), Is.EqualTo(TimeSpan.FromMinutes(5)));
        });
    }

    [Test]
    public void Clock_FiresTimersInDueOrder()
    {
        var clock = new VirtualAudioClock();
        var order = new List<int>();
        _ = Task.Delay(TimeSpan.FromMilliseconds(200), clock).ContinueWith(_ => order.Add(2), TaskContinuationOptions.ExecuteSynchronously);
        _ = Task.Delay(TimeSpan.FromMilliseconds(100), clock).ContinueWith(_ => order.Add(1), TaskContinuationOptions.ExecuteSynchronously);

        var firedTimers = clock.Advance(TimeSpan.FromMilliseconds(250));

        Assert.Multiple(() =>
        {
            Assert.That(order, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(firedTimers, Is.EqualTo(2));
        });
    }

    [Test]
    public void Clock_AdvanceCountsOnlyTimersThatAreDue()
    {
        var clock = new VirtualAudioClock();
        var callbackCount = 0;
        using var timer = clock.CreateTimer(_ => callbackCount++, null, TimeSpan.FromMilliseconds(200), Timeout.InfiniteTimeSpan);

        var beforeDue = clock.Advance(TimeSpan.FromMilliseconds(100));
        var atDue = clock.Advance(TimeSpan.FromMilliseconds(100));

        Assert.Multiple(() =>
        {
            Assert.That(beforeDue, Is.Zero);
            Assert.That(atDue, Is.EqualTo(1));
            Assert.That(callbackCount, Is.EqualTo(1));
        });
    }

    [Test]
    public void Clock_DisposedTimerDoesNotFireOrCount()
    {
        var clock = new VirtualAudioClock();
        var callbackCount = 0;
        var timer = clock.CreateTimer(_ => callbackCount++, null, TimeSpan.FromMilliseconds(100), Timeout.InfiniteTimeSpan);
        timer.Dispose();

        var firedTimers = clock.Advance(TimeSpan.FromMilliseconds(100));

        Assert.Multiple(() =>
        {
            Assert.That(firedTimers, Is.Zero);
            Assert.That(callbackCount, Is.Zero);
        });
    }
}
