namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Support;

/// <summary>
/// Waits until the thread pool has nothing queued and nothing running. The code under test continues on the thread pool after every
/// timer of a <see cref="VirtualAudioClock"/> and every signal, so an idle pool means it has finished reacting and only waits for virtual
/// time or a new command. Unlike a fixed real-time wait, the result does not depend on how busy the computer is.
/// Valid because the fixtures of this assembly run one after another.
/// </summary>
internal static class ThreadPoolIdle
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan HostMeasurement = TimeSpan.FromMilliseconds(100);
    private static readonly Lazy<int> InitialHostWorkers = new(MeasureHostWorkers);
    private static int _lowestSeen = int.MaxValue;

    /// <summary>Completes when only the calling test is active; throws after 30 real seconds.</summary>
    public static async Task WaitAsync()
    {
        // Leaves the current call stack first: the test may have been resumed from inside code that still has to finish.
        await Task.Yield();
        var hostWorkers = Math.Min(InitialHostWorkers.Value, Volatile.Read(ref _lowestSeen));
        var started = TimeProvider.System.GetTimestamp();
        var spin = new SpinWait();
        while (!IsIdle(hostWorkers))
        {
            if (TimeProvider.System.GetElapsedTime(started) > Limit)
            {
                throw new TimeoutException($"The thread pool did not become idle within {Limit}: {OtherWorkers()} other workers are busy instead of {hostWorkers}, {ThreadPool.PendingWorkItemCount} work items are queued. Either something blocks a pool thread or the code under test keeps running without waiting for time to pass.");
            }

            spin.SpinOnce(sleep1Threshold: 200);
        }
    }

    /// <summary>
    /// The order matters. A work item that was running at the first look and queued another one before it ended would leave both the queue and
    /// the workers looking idle for a moment; it also raises the completed count, which gives it away.
    /// </summary>
    private static bool IsIdle(int hostWorkers)
    {
        var completed = ThreadPool.CompletedWorkItemCount;
        if (ThreadPool.PendingWorkItemCount != 0)
        {
            return false;
        }

        var others = OtherWorkers();
        if (others < hostWorkers)
        {
            Volatile.Write(ref _lowestSeen, others);
        }

        return others <= hostWorkers && ThreadPool.PendingWorkItemCount == 0 && ThreadPool.CompletedWorkItemCount == completed;
    }

    /// <summary>The test host keeps some pool threads blocked for the whole run; they are the fewest workers seen busy over a short time.</summary>
    private static int MeasureHostWorkers()
    {
        var fewest = int.MaxValue;
        var started = TimeProvider.System.GetTimestamp();
        while (TimeProvider.System.GetElapsedTime(started) < HostMeasurement)
        {
            fewest = Math.Min(fewest, OtherWorkers());
            Thread.Sleep(1);
        }

        return fewest;
    }

    private static int OtherWorkers()
    {
        ThreadPool.GetMaxThreads(out var max, out _);
        ThreadPool.GetAvailableThreads(out var available, out _);
        return max - available - (Thread.CurrentThread.IsThreadPoolThread ? 1 : 0);
    }
}
