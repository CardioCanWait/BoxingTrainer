using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Small plans and shared lookups for the tests that run a workout on the virtual clock of <see cref="ExecutionTestRig"/>.</summary>
internal static class WorkoutRunFixtures
{
    internal static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);

    internal static WorkoutPlan Plan(params RoundPlan[] rounds) => WorkoutPlanFixtures.Workout(rounds);

    internal static RoundPlan SimpleRound(string id, int seconds, int rest = 0) =>
        WorkoutPlanFixtures.Round(id, seconds, rest, ReferenceTimings.TimedDrill(id + "-d", DrillExecutionMode.IndividualCommands, seconds));

    internal static IEnumerable<TimeSpan> Starts(ExecutionTestRig rig, string name) => rig.Plays(name).Select(p => p.Start);
}
