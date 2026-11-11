using Ccw.Boxing.BoxingTrainer.Domain.Execution;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Execution;

/// <summary>How a workout run ended: the plan, the terminal state, the training time and every pace change.</summary>
/// <param name="WorkoutPlanId">Id of the plan that was run.</param>
/// <param name="FinalState">Completed or Interrupted.</param>
/// <param name="TrainingElapsed">Training time (pauses excluded) when the run ended.</param>
/// <param name="PaceAdjustments">Pace changes in order.</param>
public sealed record WorkoutRunSummary(string WorkoutPlanId, WorkoutExecutionState FinalState, TimeSpan TrainingElapsed, IReadOnlyList<PaceAdjustment> PaceAdjustments);
