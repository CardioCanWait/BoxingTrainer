using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;

/// <summary>
/// Where one run is in the warm-up explanation (<see cref="PureWarmUpExplanation"/>): the part to tell next, which moves on only once it was told to its end.
/// <see cref="WorkoutRun"/> reads it from its single execution flow. A workout without called combinations has nothing to explain. Not kept in checkpoints: a
/// recovered workout starts the talk over.
/// </summary>
internal sealed class WarmUpExplanation
{
    private IReadOnlyList<AudioFragmentKey> _parts;
    private int _next;
    private readonly object _gate = new();

    private WarmUpExplanation(IReadOnlyList<AudioFragmentKey> parts, bool enabled)
    {
        _parts = parts;
        _next = enabled ? 0 : parts.Count;
    }

    /// <summary>The part to tell next; null when there is none left.</summary>
    public AudioFragmentKey? Next
    {
        get
        {
            lock (_gate)
            {
                return _next < _parts.Count ? _parts[_next] : null;
            }
        }
    }

    /// <summary>Enables the explanation from its beginning or suppresses the remaining parts.</summary>
    public void SetEnabled(bool enabled)
    {
        lock (_gate)
        {
            if (enabled && _next >= _parts.Count && _parts.Count > 0)
            {
                _next = 0;
            }
            else if (!enabled)
            {
                _next = _parts.Count;
            }
        }
    }

    /// <summary>The explanation for a workout; empty when switched off or when the workout has no called combinations.</summary>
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
