using Ccw.Boxing.BoxingTrainer.Domain.Planning;

namespace Ccw.Boxing.BoxingTrainer.Application.Features.Planning.Queries;

/// <summary>Asks for a whole matrix of workouts to be planned, validated, scored and serialized as review documents.</summary>
/// <param name="Spec">The matrix of workouts to cover.</param>
public sealed record ExportWorkoutBatchQuery(WorkoutBatchSpec Spec);
