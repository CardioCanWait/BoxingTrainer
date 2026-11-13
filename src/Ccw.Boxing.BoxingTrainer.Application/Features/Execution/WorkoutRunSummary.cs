using Ccw.Boxing.BoxingTrainer.Domain.Execution;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution;

/// <summary>How a workout run ended: the plan, the terminal state, the training time and every pace change.</summary>
/// <param name="WorkoutPlanId">Id of the plan that was run.</param>
/// <param name="FinalState">Completed or Interrupted.</param>
/// <param name="TrainingElapsed">Training time (pauses excluded) when the run ended.</param>
/// <param name="PaceAdjustments">Pace changes in order.</param>
/// <param name="HistoryEntryId">Id of the history entry the session was written as (what post-workout feedback refers to); null exactly when <paramref name="HistoryRecorded"/> is false.</param>
/// <param name="HistoryRecorded">True when the session was written to the workout history; false when it was not recorded (interrupted without confirmation, no training time yet, or the store failed).</param>
public sealed record WorkoutRunSummary(string WorkoutPlanId, WorkoutExecutionState FinalState, TimeSpan TrainingElapsed, IReadOnlyList<PaceAdjustment> PaceAdjustments, bool HistoryRecorded = false, string? HistoryEntryId = null);
