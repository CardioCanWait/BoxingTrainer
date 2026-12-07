using System.Collections.Immutable;
using Ccw.Sports.BoxingTrainer.Application.Features.Planning.Queries;
using Ccw.Sports.BoxingTrainer.Domain.Planning;
using Ccw.Sports.BoxingTrainer.Domain.Validation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Planning;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Planning.Services;

/// <summary>
/// Orchestrates workout planning: <see cref="WorkoutPlanner"/> assembles a workout from a request, <see cref="WorkoutValidator"/> checks it and
/// <see cref="WorkoutQualityScorer"/> scores it, all deterministic and offline. A batch query repeats this for every workout of a
/// <see cref="WorkoutBatchSpec"/> and serializes each as a review document through <see cref="PureWorkoutReviewJson"/>, collecting workouts that cannot
/// be planned as failures instead of aborting the batch. Holds no state, so it is safe to share.
/// </summary>
public sealed class WorkoutPlanningService(WorkoutPlanner planner, WorkoutValidator validator)
{
    /// <summary>Plans, validates and scores one workout.</summary>
    /// <exception cref="DomainValidationException">The request cannot be planned (unknown ruleset, unavailable mandatory technique, rounds too small or the total over the cap).</exception>
    public PlannedWorkout Handle(PlanWorkoutQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return Plan(query.Request, query.WorkoutId, query.TemplateId);
    }

    /// <summary>Plans, validates, scores and serializes every workout of the batch spec.</summary>
    /// <exception cref="OperationCanceledException">The token was cancelled between two workouts.</exception>
    public WorkoutBatchExport Handle(ExportWorkoutBatchQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var items = ImmutableArray.CreateBuilder<WorkoutBatchItem>();
        var failures = ImmutableArray.CreateBuilder<WorkoutBatchFailure>();
        foreach (var (id, request) in query.Spec.Expand())
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var planned = Plan(request, id);
                var json = PureWorkoutReviewJson.Serialize(planned.Plan, planned.Report, planned.Score, request);
                items.Add(new WorkoutBatchItem(id, id + ".json", json, planned.Score.Total, planned.Report.IsValid, planned.Report.ErrorCount, planned.Report.WarningCount));
            }
            catch (DomainValidationException ex)
            {
                failures.Add(new WorkoutBatchFailure(id, ex.Message));
            }
        }

        var index = PureWorkoutReviewJson.SerializeIndex(
            items.Select(i => new PureWorkoutReviewJson.IndexEntry(i.Id, i.FileName, i.Total, i.IsValid, i.ErrorCount, i.WarningCount)),
            failures.Select(f => new PureWorkoutReviewJson.IndexFailure(f.Id, f.Message)));
        return new WorkoutBatchExport(items.ToImmutable(), failures.ToImmutable(), index);
    }

    private PlannedWorkout Plan(WorkoutPlanRequest request, string? id, string? templateId = null)
    {
        // A plan built with longer or shorter combinations is another workout than the one of the same day without, so it gets its own id (checkpoints and history refer to plans by id).
        var plan = planner.Plan(request, id is null || request.ComboLengthStep == 0 ? id : $"{id}-{(request.ComboLengthStep > 0 ? "longer" : "shorter")}", templateId);
        var report = validator.Validate(plan);
        return new PlannedWorkout(plan, report, WorkoutQualityScorer.Score(plan, report));
    }
}
