using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>A run started by a southpaw publishes that stance for the screen and speaks the mirrored side.</summary>
[TestFixture]
public sealed class SouthpawRunTests
{
    [TestCase(FighterStance.Orthodox, "right-low-kick")]
    [TestCase(FighterStance.Southpaw, "left-low-kick")]
    public async Task ARun_SpeaksAndPublishesTheSavedStance(FighterStance stance, string expectedClip)
    {
        var stances = new FighterStanceService(new InMemorySettings());
        stances.Handle(new SaveFighterStanceCommand(stance));
        var rig = new ExecutionTestRig(stances);
        var kick = new TechniqueCall("rear-low-kick", TechniqueCategory.Kick, StanceLimb.RearLeg, TargetLevel.Low);
        var drill = new DrillPlan("d", WorkoutObjective.Technique, DrillExecutionMode.IndividualCommands, [kick], TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(2));
        var plan = WorkoutPlanFixtures.Workout([WorkoutPlanFixtures.Round("r1", 5, 0, [drill])]);

        var run = rig.Engine.Handle(new StartWorkoutCommand(plan));
        await rig.PumpUntilDone(run, TimeSpan.FromMinutes(5));

        Assert.Multiple(() =>
        {
            Assert.That(rig.Plays(expectedClip), Is.Not.Empty);
            Assert.That(rig.Engine.Snapshot!.Stance, Is.EqualTo(stance));
        });
    }
}
