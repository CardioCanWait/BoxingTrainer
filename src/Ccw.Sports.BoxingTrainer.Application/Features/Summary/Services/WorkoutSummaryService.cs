using Ccw.Sports.BoxingTrainer.Application.Features.Summary.Queries;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Summary.Services;

/// <summary>
/// Backs the workout summary page: returns the <see cref="WorkoutOutline"/> of a plan. It only reads the plan; it starts no session, plays no audio and
/// touches no storage, so a summary can be opened for any workout at any time. The wording and language are added by the presentation layer.
/// </summary>
public sealed class WorkoutSummaryService
{
    /// <summary>Describes the workout in running order.</summary>
    public WorkoutOutline Handle(GetWorkoutSummaryQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return PureWorkoutOutline.Create(query.Plan);
    }
}
