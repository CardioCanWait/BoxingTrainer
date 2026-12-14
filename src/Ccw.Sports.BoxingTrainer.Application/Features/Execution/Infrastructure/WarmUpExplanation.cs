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
    private readonly IReadOnlyList<AudioFragmentKey> _parts;
    private int _next;

    private WarmUpExplanation(IReadOnlyList<AudioFragmentKey> parts) => _parts = parts;

    /// <summary>The part to tell next; null when there is none left.</summary>
    public AudioFragmentKey? Next => _next < _parts.Count ? _parts[_next] : null;

    /// <summary>The explanation for a workout; empty when switched off or when the workout has no called combinations.</summary>
    public static WarmUpExplanation For(WorkoutPlan plan, bool enabled, TechniqueCueStyle cueStyle, FighterStance stance) =>
        new(enabled && plan.Rounds.Any(r => r.Drills.Any(d => d.ExecutionMode == DrillExecutionMode.CalledCombination
            && PureDrillCuePlan.Create(d, cueStyle, stance).Units.Count > 0)) ? PureWarmUpExplanation.Parts() : []);

    /// <summary>The next part was told to its end.</summary>
    public void Told() => _next++;

    /// <summary>Tells nothing more, because the voice cannot say a part.</summary>
    public void GiveUp() => _next = _parts.Count;
}
