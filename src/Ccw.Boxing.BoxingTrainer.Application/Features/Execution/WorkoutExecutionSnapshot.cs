using Ccw.Boxing.BoxingTrainer.Domain.Execution;
using Ccw.Boxing.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution;

/// <summary>
/// Point-in-time view of a running workout for the screen: state (and what a pause interrupted), position (block, kind,
/// drill), training time (pauses excluded), time inside and length of the current block or rest, and the pace in force.
/// </summary>
/// <param name="State">Current state.</param>
/// <param name="PausedFrom">The state a pause interrupted; null when not paused.</param>
/// <param name="BlockIndex">Zero-based block (warm-up, rounds, cooldown) or -1 before the first block.</param>
/// <param name="BlockKind">Role of the current block; null before the first block.</param>
/// <param name="DrillIndex">Zero-based drill inside the block, or -1 outside a drill.</param>
/// <param name="TrainingElapsed">Training time so far.</param>
/// <param name="SegmentElapsed">Time inside the current block or rest.</param>
/// <param name="SegmentDuration">Length of the current block or rest.</param>
/// <param name="PacePercent">Pace as percent of nominal.</param>
/// <param name="StopRequested">True while an early stop awaits the user's confirmation (the workout is paused meanwhile).</param>
public sealed record WorkoutExecutionSnapshot(
    WorkoutExecutionState State,
    WorkoutExecutionState? PausedFrom,
    int BlockIndex,
    WorkoutBlockKind? BlockKind,
    int DrillIndex,
    TimeSpan TrainingElapsed,
    TimeSpan SegmentElapsed,
    TimeSpan SegmentDuration,
    int PacePercent,
    bool StopRequested = false);
