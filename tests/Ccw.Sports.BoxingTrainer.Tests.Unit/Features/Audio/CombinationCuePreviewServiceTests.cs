using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Workouts;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>Checks cue preview access to the shared workout audio queue.</summary>
[TestFixture]
public sealed class CombinationCuePreviewServiceTests
{
    [Test]
    public async Task IdlePreviewPlaysRequestedEffect()
    {
        var rig = new ExecutionTestRig();
        var service = new CombinationCuePreviewService(rig.Audio, rig.Registry);
        await service.Handle(new PreviewCombinationCueCommand(AudioEffectCue.SoftBeep));
        Assert.That(rig.Player.Effects.Select(e => e.Cue), Is.EqualTo(new[] { AudioEffectCue.SoftBeep }));
    }

    [Test]
    public async Task RunningWorkoutPreventsPreview()
    {
        var rig = new ExecutionTestRig();
        var service = new CombinationCuePreviewService(rig.Audio, rig.Registry);
        using var cancel = new CancellationTokenSource();
        var run = rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.Drill("d", DrillExecutionMode.TimedSelfPacedRepetition, 20))])), cancel.Token);
        await rig.Pump(TimeSpan.FromSeconds(1));
        await service.Handle(new PreviewCombinationCueCommand(AudioEffectCue.SoftBeep));
        Assert.That(rig.Player.Effects, Is.Empty);
        await cancel.CancelAsync();
        await rig.PumpUntilDone(run, TimeSpan.FromMinutes(1));
    }
}
