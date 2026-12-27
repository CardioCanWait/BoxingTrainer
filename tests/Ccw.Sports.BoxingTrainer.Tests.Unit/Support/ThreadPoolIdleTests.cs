using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Support;

/// <summary>The workout tests rely on <see cref="ThreadPoolIdle"/> to see all work finished, however long it takes and however often it moves to another thread.</summary>
[TestFixture]
public sealed class ThreadPoolIdleTests
{
    [Test]
    public async Task Wait_LastsUntilSlowWorkThatKeepsQueuingMoreWorkHasEnded()
    {
        const int Steps = 10;
        var done = 0;

        void Step()
        {
            // Far longer than any fixed wait the tests could afford, as on a busy computer.
            Thread.Sleep(20);
            if (Interlocked.Increment(ref done) < Steps)
            {
                ThreadPool.QueueUserWorkItem(_ => Step());
            }
        }

        ThreadPool.QueueUserWorkItem(_ => Step());
        await ThreadPoolIdle.WaitAsync();

        Assert.That(Volatile.Read(ref done), Is.EqualTo(Steps));
    }

    [Test]
    public async Task Wait_DoesNotMistakeOneLongWorkItemForTheTestHost()
    {
        var done = false;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            Thread.Sleep(400);
            Volatile.Write(ref done, true);
        });

        await ThreadPoolIdle.WaitAsync();

        Assert.That(Volatile.Read(ref done), Is.True);
    }

    [Test]
    public async Task Wait_CoversASignalThatContinuesOnAnotherThread()
    {
        var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var other = new TaskCompletionSource();
        var reacted = false;

        async Task ReactAsync()
        {
            await Task.WhenAny(signal.Task, other.Task);
            Thread.Sleep(20);
            Volatile.Write(ref reacted, true);
        }

        _ = ReactAsync();
        await ThreadPoolIdle.WaitAsync();
        Assert.That(Volatile.Read(ref reacted), Is.False, "code that waits for a signal counts as idle");

        signal.SetResult();
        await ThreadPoolIdle.WaitAsync();
        Assert.That(Volatile.Read(ref reacted), Is.True);
    }
}
