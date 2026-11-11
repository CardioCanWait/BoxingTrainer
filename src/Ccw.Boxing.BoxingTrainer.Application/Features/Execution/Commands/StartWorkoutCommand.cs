using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution.Commands;

/// <summary>Starts running <paramref name="Plan"/>: lead-in cue, then warm-up, rounds, rests and cooldown in order.</summary>
/// <param name="Plan">The workout to run.</param>
public sealed record StartWorkoutCommand(WorkoutPlan Plan);
