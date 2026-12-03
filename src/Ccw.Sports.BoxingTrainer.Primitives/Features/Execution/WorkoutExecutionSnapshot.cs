using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

/// <summary>
/// Point-in-time view of a running workout for the screen: state (and what a pause interrupted), position (block, kind,
/// drill), training time (pauses excluded), time inside and length of the current block or rest, the pace in force and the move of a called combination the
/// coach is saying right now.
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
/// <param name="SpokenMove">Zero-based move of the current called combination that is being said (kept through the pause before the next one), or -1 while the combination is not being said.</param>
/// <param name="CalledMoves">How many moves, from the first, the latest call of the current drill said (a shortened finisher says fewer than it has); zero before the first call.</param>
/// <param name="CueStyle">Whether the six standard punches are called, and to be shown, as numbers.</param>
/// <param name="Stance">The stance the run was started with, which decides what is called and shown as left or right.</param>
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
    bool StopRequested = false,
    int SpokenMove = -1,
    int CalledMoves = 0,
    TechniqueCueStyle CueStyle = TechniqueCueStyle.Names,
    FighterStance Stance = FighterStance.Orthodox);
