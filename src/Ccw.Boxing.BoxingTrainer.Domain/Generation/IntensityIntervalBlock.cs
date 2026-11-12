using Ccw.Boxing.BoxingTrainer.Domain.Workouts;

namespace Ccw.Boxing.BoxingTrainer.Domain.Generation;

/// <summary>
/// One generated high-intensity block: the work/rest <see cref="Schedule"/> (to be set on a <see cref="RoundPlan"/>) and the
/// <see cref="WorkDrill"/> performed in every work period (its duration equals the work duration). Produced by
/// <see cref="IntensityIntervalGenerator"/>.
/// </summary>
/// <param name="Schedule">Work/rest structure; rest only between work periods.</param>
/// <param name="WorkDrill">Conditioning-mode drill repeated in each work period.</param>
public sealed record IntensityIntervalBlock(IntervalSchedule Schedule, DrillPlan WorkDrill);
