using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;

/// <summary>
/// Tracks which warm-up explanation part is next (<see cref="PureWarmUpExplanation"/>), advancing only after playback finishes.
/// <see cref="WorkoutRun"/> reads it from its single execution flow; changing the preference suppresses or resumes remaining parts.
/// A workout without called combinations has nothing to explain. Checkpoints do not store this cursor, so a recovered workout starts over.
/// </summary>
internal sealed class WarmUpExplanation
{
    private readonly IReadOnlyList<AudioFragmentKey> _parts;
    private int _next;
    private bool _enabled;
    private readonly object _gate = new();

    private WarmUpExplanation(IReadOnlyList<AudioFragmentKey> parts, bool enabled)
    {
        _parts = parts;
        _enabled = enabled;
    }

    /// <summary>The part to tell next; null when there is none left.</summary>
    public AudioFragmentKey? Next
    {
        get
        {
            lock (_gate)
            {
                return _enabled && _next < _parts.Count ? _parts[_next] : null;
            }
        }
    }

    /// <summary>Whether remaining explanation parts may be spoken.</summary>
    public bool IsEnabled
    {
        get
        {
            lock (_gate)
            {
                return _enabled;
            }
        }
    }

    /// <summary>Enables or suppresses explanation playback while preserving the current position.</summary>
    public void SetEnabled(bool enabled)
    {
        lock (_gate)
        {
            _enabled = enabled;
        }
    }

    /// <summary>The explanation for a workout; playback is suppressed when switched off, or absent when the workout has no called combinations.</summary>
    public static WarmUpExplanation For(WorkoutPlan plan, bool enabled, TechniqueCueStyle cueStyle, FighterStance stance) =>
        new(plan.Rounds.Any(r => r.Drills.Any(d => d.ExecutionMode == DrillExecutionMode.CalledCombination
            && PureDrillCuePlan.Create(d, cueStyle, stance).Units.Count > 0)) ? PureWarmUpExplanation.Parts() : [], enabled);

    /// <summary>The next part was told to its end.</summary>
    public void Told()
    {
        lock (_gate)
        {
            _next++;
        }
    }

    /// <summary>Tells nothing more, because the voice cannot say a part.</summary>
    public void GiveUp()
    {
        lock (_gate)
        {
            _next = _parts.Count;
        }
    }
}
