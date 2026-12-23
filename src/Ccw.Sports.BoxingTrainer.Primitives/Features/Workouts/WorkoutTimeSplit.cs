namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// The length of a workout in three parts that add up to the whole, so the screens can state the workout itself apart from the warm-up and the cool-down.
/// A part the workout does not have is zero. Built by <see cref="PureWorkoutSplit"/> and by the customization conversion.
/// </summary>
/// <param name="WarmUp">The warm-up and the transition rest after it.</param>
/// <param name="Workout">The main rounds and the rests between them.</param>
/// <param name="CoolDown">The cool-down and the transition rest before it.</param>
public sealed record WorkoutTimeSplit(TimeSpan WarmUp, TimeSpan Workout, TimeSpan CoolDown);
