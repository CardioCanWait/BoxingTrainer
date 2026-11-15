using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;

namespace Ccw.Sports.BoxingTrainer.Application.Features.Execution.Services;

/// <summary>
/// Moves a running workout between drills: <see cref="SkipDrillCommand"/> ends the drill being run so the next one starts at once. Acts on the run held by the
/// <see cref="ActiveWorkoutRegistry"/> and is ignored when nothing is running or the workout is not inside a drill. Register as a singleton.
/// </summary>
public sealed class WorkoutDrillService(ActiveWorkoutRegistry registry)
{
    /// <summary>Skips the drill being run and moves on to the next one; false when there is no running drill to skip.</summary>
    public bool Handle(SkipDrillCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return registry.Current?.SkipDrill() ?? false;
    }
}
