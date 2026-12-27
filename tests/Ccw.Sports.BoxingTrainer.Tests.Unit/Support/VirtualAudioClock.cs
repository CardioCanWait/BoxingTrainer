namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Support;

/// <summary>
/// A <see cref="TimeProvider"/> whose time only moves when a test calls <see cref="Advance"/>. Timers (and therefore
/// <c>Task.Delay(..., clock)</c>) fire in due-time order while time advances, running their continuations inline on the
/// calling thread, so audio tests are fully deterministic without real waiting. Shared by <see cref="MockAudioPlayer"/>
/// and the scheduler under test so both observe the same virtual time. Timer bookkeeping is lock-protected because the workout
/// engine creates timers from thread-pool continuations while a test advances time; callbacks run outside the lock.
/// </summary>
public sealed class VirtualAudioClock : TimeProvider
{
    private readonly DateTimeOffset _origin = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private readonly object _lock = new();
    private readonly List<VirtualTimer> _timers = [];
    private TimeSpan _elapsed;

    /// <summary>Number of timers currently scheduled; useful for proving asynchronous view-model work was cleaned up.</summary>
    public int ScheduledTimerCount
    {
        get
        {
            lock (_lock)
            {
                return _timers.Count;
            }
        }
    }

    /// <summary>Virtual time since the clock was created.</summary>
    public TimeSpan Elapsed
    {
        get
        {
            lock (_lock)
            {
                return _elapsed;
            }
        }
    }

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => _origin + Elapsed;

    /// <summary>Ticks per second of <see cref="GetTimestamp"/>; equal to <see cref="TimeSpan.TicksPerSecond"/> so one timestamp tick is one virtual tick.</summary>
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <summary>Called on every read of the time, on the reading thread; lets a test act exactly while the code under test is deciding what to do next.</summary>
    public Action? TimeRead { get; set; }

    /// <summary>Virtual monotonic timestamp, so <see cref="TimeProvider.GetElapsedTime(long)"/> follows <see cref="Advance"/> instead of the wall clock.</summary>
    public override long GetTimestamp()
    {
        var now = Elapsed.Ticks;
        TimeRead?.Invoke();
        return now;
    }

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new VirtualTimer(this, callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    /// <summary>
    /// Moves time forward and lets everything a timer sets off finish before time moves on to the next timer, so work started by one timer sees
    /// the exact time and can start the next timer within the same <paramref name="span"/>. Use it when asynchronous code reacts to the timers.
    /// </summary>
    public async Task AdvanceAsync(TimeSpan span)
    {
        await ThreadPoolIdle.WaitAsync();
        var target = Elapsed + span;
        while (FireNext(target))
        {
            await ThreadPoolIdle.WaitAsync();
        }
    }

    /// <summary>Moves time forward, fires due timers earliest first without waiting for what they set off, and returns the number of callbacks invoked.</summary>
    public int Advance(TimeSpan span)
    {
        var target = Elapsed + span;
        var firedCount = 0;
        while (FireNext(target))
        {
            firedCount++;
        }

        return firedCount;
    }

    /// <summary>Moves to the earliest timer due by <paramref name="target"/> and fires it; without one moves to <paramref name="target"/> and returns false.</summary>
    private bool FireNext(TimeSpan target)
    {
        Action invokeCallback;
        lock (_lock)
        {
            if (_timers.Where(t => t.Due <= target).OrderBy(t => t.Due).FirstOrDefault() is not { } next)
            {
                _elapsed = target;
                return false;
            }

            _elapsed = next.Due > _elapsed ? next.Due : _elapsed;
            invokeCallback = next.RemoveFromScheduleAndGetCallback();
        }

        invokeCallback();
        return true;
    }

    private sealed class VirtualTimer(VirtualAudioClock clock, TimerCallback callback, object? state) : ITimer
    {
        private TimeSpan _period = Timeout.InfiniteTimeSpan;

        public TimeSpan Due { get; private set; } = TimeSpan.MaxValue;

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (clock._lock)
            {
                clock._timers.Remove(this);
                _period = period;
                if (dueTime == Timeout.InfiniteTimeSpan)
                {
                    Due = TimeSpan.MaxValue;
                    return true;
                }

                Due = clock._elapsed + dueTime;
                clock._timers.Add(this);
                return true;
            }
        }

        public Action RemoveFromScheduleAndGetCallback()
        {
            clock._timers.Remove(this);
            if (_period != Timeout.InfiniteTimeSpan && _period > TimeSpan.Zero)
            {
                Due += _period;
                clock._timers.Add(this);
            }

            return () => callback(state);
        }

        public void Dispose()
        {
            lock (clock._lock)
            {
                clock._timers.Remove(this);
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
