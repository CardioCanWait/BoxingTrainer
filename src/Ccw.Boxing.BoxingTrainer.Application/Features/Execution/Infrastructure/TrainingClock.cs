namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Infrastructure;

/// <summary>
/// Stopwatch of training time on a <see cref="TimeProvider"/>: runs while the workout is active or resting and stands
/// still while paused or preparing, so everything measured on it (round ends, pace-adjustment offsets, history duration)
/// ignores pauses. Elapsed time is reported in whole milliseconds because the domain stores it that way. Not thread-safe;
/// the owning run serialises access.
/// </summary>
internal sealed class TrainingClock(TimeProvider time, TimeSpan initial)
{
    private TimeSpan _accumulated = initial;
    private long? _runningSince;

    /// <summary>True while the clock is counting.</summary>
    public bool IsRunning => _runningSince is not null;

    /// <summary>Training time so far, truncated to whole milliseconds.</summary>
    public TimeSpan Elapsed
    {
        get
        {
            var total = _runningSince is { } since ? _accumulated + time.GetElapsedTime(since) : _accumulated;
            return TimeSpan.FromMilliseconds(Math.Floor(total.TotalMilliseconds));
        }
    }

    /// <summary>Starts counting; no effect when already running.</summary>
    public void Start() => _runningSince ??= time.GetTimestamp();

    /// <summary>Stops counting and keeps the time so far.</summary>
    public void Stop()
    {
        if (_runningSince is { } since)
        {
            _accumulated += time.GetElapsedTime(since);
            _runningSince = null;
        }
    }
}
