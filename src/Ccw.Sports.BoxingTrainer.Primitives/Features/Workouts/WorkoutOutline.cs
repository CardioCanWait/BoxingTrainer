using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;

namespace Ccw.Sports.BoxingTrainer.Primitives.Features.Workouts;

/// <summary>
/// The structured, string-free description of a whole workout in running order, built by <see cref="PureWorkoutOutline"/>. It carries only facts (goal, blocks,
/// drills, techniques, cadences, rests); the presentation layer turns them into localized text, so the same outline can feed any wording or language.
/// </summary>
/// <param name="Goal">The workout's overall objective, shown to the user as its goal.</param>
/// <param name="TrainingMode">Heavy bag or shadowboxing.</param>
/// <param name="Intensity">Overall intensity from 1 to 10.</param>
/// <param name="RoundCount">Number of main rounds, excluding the warm-up and cooldown.</param>
/// <param name="TotalDuration">Displayed duration of the whole workout, matching <see cref="WorkoutPlan.TotalDuration"/>.</param>
/// <param name="Blocks">Warm-up, rounds and cooldown in running order.</param>
public sealed record WorkoutOutline(
    WorkoutObjective Goal,
    TrainingMode TrainingMode,
    int Intensity,
    int RoundCount,
    TimeSpan TotalDuration,
    IReadOnlyList<OutlineBlock> Blocks);

/// <summary>One warm-up, round or cooldown of an outline, with the rest that follows it.</summary>
/// <param name="Kind">Role of the block.</param>
/// <param name="RoundNumber">One-based number among the main rounds; <see langword="null"/> for the warm-up and cooldown.</param>
/// <param name="Focus">Focus of this block, which may differ from the workout goal.</param>
/// <param name="Duration">Length of the block.</param>
/// <param name="Intervals">Optional work/rest structure inside the block.</param>
/// <param name="Drills">Drills in order.</param>
/// <param name="RestAfter">Rest after the block; zero for the last block.</param>
public sealed record OutlineBlock(
    WorkoutBlockKind Kind,
    int? RoundNumber,
    WorkoutObjective Focus,
    TimeSpan Duration,
    IntervalSchedule? Intervals,
    IReadOnlyList<OutlineDrill> Drills,
    TimeSpan RestAfter);

/// <summary>
/// One drill of an outline block. Consecutive identical, non-finisher called combinations are represented once, with
/// <see cref="RepetitionCount"/> and summed duration, so the summary can show the authored progression compactly.
/// </summary>
/// <param name="Mode">How the coach delivers the drill.</param>
/// <param name="Techniques">Ordered technique sequence.</param>
/// <param name="Duration">Time allotted to the drill.</param>
/// <param name="CommandInterval">Intended spacing between announced techniques.</param>
/// <param name="RepeatInterval">Coach repeat cadence; set only for coach-paced repetition.</param>
/// <param name="IsFinisher">Whether the drill is a short high-effort finisher.</param>
/// <param name="RepetitionCount">Number of consecutive matching calls represented by this drill.</param>
public sealed record OutlineDrill(
    DrillExecutionMode Mode,
    IReadOnlyList<TechniqueCall> Techniques,
    TimeSpan Duration,
    TimeSpan CommandInterval,
    TimeSpan? RepeatInterval,
    bool IsFinisher,
    int RepetitionCount = 1);
