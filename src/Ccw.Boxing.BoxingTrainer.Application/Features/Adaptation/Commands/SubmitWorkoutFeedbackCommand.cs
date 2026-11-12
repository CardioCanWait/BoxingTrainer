using Ccw.Boxing.BoxingTrainer.Domain.Adaptation;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Adaptation.Commands;

/// <summary>Applies the user's three post-workout answers to their adaptation profile. The feedback must refer to a recorded history entry. Handled by <c>FeedbackAdaptationService</c>.</summary>
public sealed record SubmitWorkoutFeedbackCommand(WorkoutFeedback Feedback);
