using Ccw.Boxing.BoxingTrainer.Domain.Execution;
using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>
/// Starts running <paramref name="Plan"/>: lead-in cue, then warm-up, rounds, rests and cooldown in order. With
/// <paramref name="ResumeFrom"/> the run continues an interrupted workout at the checkpointed block and pace; it then starts
/// paused so nothing is spoken before the user is ready, and the drill that contained the interruption restarts its cues.
/// </summary>
/// <param name="Plan">The workout to run.</param>
/// <param name="ResumeFrom">Checkpoint of the same plan to continue from, or null to start from the beginning.</param>
public sealed record StartWorkoutCommand(WorkoutPlan Plan, WorkoutCheckpoint? ResumeFrom = null);
