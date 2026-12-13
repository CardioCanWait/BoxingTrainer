using Ccw.Sports.BoxingTrainer.Domain.Generation;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>
/// Writes the reference timings of a drill plan in terms of how long they last at the normal pace (see <see cref="CallTiming.NominalSpeedUp"/>), so that the
/// engine tests can state the seconds they expect to pass on the virtual clock. Used by the engine and view model tests.
/// </summary>
internal static class ReferenceTimings
{
    private static readonly TimeSpan LegacyAddedAudioPause = TimeSpan.FromMilliseconds(240);

    /// <summary>The reference time that lasts <paramref name="seconds"/> at the normal pace.</summary>
    public static TimeSpan Lasting(double seconds) => TimeSpan.FromMilliseconds(Math.Round(seconds * 1000 * CallTiming.NominalSpeedUp, MidpointRounding.AwayFromZero));

    /// <summary>The reference move pause that is heard as <paramref name="heardMilliseconds"/> of silence at the normal pace.</summary>
    public static TimeSpan MovePauseHeardAs(int heardMilliseconds) =>
        Lasting(heardMilliseconds / 1000d) - LegacyAddedAudioPause;

    /// <summary>
    /// A drill with timed commands every two seconds (every six for a coach-paced repetition) at the normal pace. A drill shorter than that interval uses its
    /// own length instead, as a plan does not allow a longer one.
    /// </summary>
    public static DrillPlan TimedDrill(string id = "d1", DrillExecutionMode mode = DrillExecutionMode.IndividualCommands, int seconds = 60) =>
        new(id, WorkoutObjective.Technique, mode, [WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()], TimeSpan.FromSeconds(seconds),
            TimeSpan.FromTicks(Math.Min(Lasting(2).Ticks, TimeSpan.FromSeconds(seconds).Ticks)), mode == DrillExecutionMode.CoachPacedRepetition ? Lasting(6) : null);
}
