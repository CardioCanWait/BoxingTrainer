using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;

/// <summary>Exercises the selected effect in real workout scheduling and deadline checks.</summary>
[TestFixture]
public sealed class SelectedCombinationCueRuntimeTests : CalledCombinationRuntimeTestBase
{
    [Test]
    public async Task ChangedCallPlaysTheSelectedEffect()
    {
        var rig = RigFor(AudioEffectCue.SimpleReload);
        var plan = Plan(18, Call("first", 1, WorkoutPlanFixtures.Jab()),
            Call("changed", 1, WorkoutPlanFixtures.Jab(), WorkoutPlanFixtures.Cross()));
        await rig.PumpUntilDone(rig.Engine.Handle(new StartWorkoutCommand(plan)), Limit, TimeSpan.FromMilliseconds(10));
        Assert.That(rig.Player.Effects, Is.Not.Empty);
        Assert.That(rig.Player.Effects.All(effect => effect.Cue == AudioEffectCue.SimpleReload), Is.True);
    }

    [Test]
    public async Task ALongerSelectedEffectDoesNotFitADeadlineThatFitsTheShortEffect()
    {
        var shortRig = RigFor(AudioEffectCue.SoftBeep);
        var longRig = RigFor(AudioEffectCue.SimpleReload);
        var first = new DrillPlan("first", WorkoutObjective.SpeedAndPower, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Cross()], TimeSpan.FromSeconds(3), LegacyCommandInterval, performTime: ReferenceTimings.Lasting(2.4));
        var changed = new DrillPlan("changed", WorkoutObjective.SpeedAndPower, DrillExecutionMode.CalledCombination,
            [WorkoutPlanFixtures.Jab()], TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(500), performTime: ReferenceTimings.Lasting(0.1));
        var plan = WorkoutPlanFixtures.Workout([new RoundPlan("r1", WorkoutObjective.Technique, TimeSpan.FromSeconds(4.5), [first, changed], 3, TimeSpan.Zero)]);
        await shortRig.PumpUntilDone(shortRig.Engine.Handle(new StartWorkoutCommand(plan)), Limit, TimeSpan.FromMilliseconds(10));
        await longRig.PumpUntilDone(longRig.Engine.Handle(new StartWorkoutCommand(plan)), Limit, TimeSpan.FromMilliseconds(10));
        Assert.That(shortRig.Player.Effects.Select(e => e.Cue), Is.EqualTo(new[] { AudioEffectCue.SoftBeep }));
        Assert.That(longRig.Player.Effects, Is.Empty);
    }

    private static ExecutionTestRig RigFor(AudioEffectCue effect)
    {
        var settings = new InMemorySettings();
        new CombinationCueSelectionService(settings).Handle(new SelectCombinationCueCommand(effect));
        var rig = ExecutionTestRig.WithVoiceSettings(new CommandSpacingService(settings), new VoiceSpeedService(settings), settings);
        rig.Player.EffectDuration = PureAudioEffect.Duration(effect);
        return rig;
    }
}
