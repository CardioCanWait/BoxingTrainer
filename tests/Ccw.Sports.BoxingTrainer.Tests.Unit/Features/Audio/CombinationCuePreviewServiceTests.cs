using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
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
    public async Task PreviewDuringSamplePauseCancelsThePendingSecondCombination()
    {
        var rig = new ExecutionTestRig();
        var sample = new VoiceSampleService(rig.Audio, new VoiceCueStyleService(new InMemorySettings()), rig.Registry,
            new CommandSpacingService(new InMemorySettings()), timeProvider: rig.Clock);
        var service = new CombinationCuePreviewService(rig.Audio, rig.Registry);
        var playing = sample.Handle(new PlayVoiceSampleCommand());
        for (var i = 0; i < 100 && rig.Player.Plays.Count < 4; i++)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));
        }
        await rig.Pump(TimeSpan.FromMilliseconds(500), TimeSpan.FromMilliseconds(50));
        Assert.That(rig.Player.Plays.Count, Is.EqualTo(4));
        var preview = service.Handle(new PreviewCombinationCueCommand(AudioEffectCue.SoftBeep));
        await rig.Pump(TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(50));
        await Task.WhenAll(playing, preview).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(rig.Player.Plays.Count, Is.EqualTo(4));
        Assert.That(rig.Player.Effects.Select(e => e.Cue), Is.EqualTo(new[] { AudioEffectCue.SoftBeep }));
    }

    [Test]
    public async Task NewPreviewCancelsThePlayingPreview()
    {
        var rig = new ExecutionTestRig();
        rig.Player.EffectDuration = TimeSpan.FromSeconds(1);
        var service = new CombinationCuePreviewService(rig.Audio, rig.Registry);
        var first = service.Handle(new PreviewCombinationCueCommand(AudioEffectCue.ElectronicBeep));
        await rig.Pump(TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(50));
        var second = service.Handle(new PreviewCombinationCueCommand(AudioEffectCue.SoftBeep));
        await rig.Pump(TimeSpan.FromSeconds(2), TimeSpan.FromMilliseconds(50));
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(rig.Player.Effects.Select(e => e.Cue), Is.EqualTo(new[] { AudioEffectCue.ElectronicBeep, AudioEffectCue.SoftBeep }));
        Assert.That(rig.Player.Effects[0].Cancelled, Is.True);
        Assert.That(rig.Player.OverlapDetected, Is.False);
    }

    [Test]
    public async Task StartingVoiceSampleCancelsAPlayingEffectPreview()
    {
        var rig = new ExecutionTestRig();
        rig.Player.EffectDuration = TimeSpan.FromSeconds(2);
        var service = new CombinationCuePreviewService(rig.Audio, rig.Registry);
        var preview = service.Handle(new PreviewCombinationCueCommand(AudioEffectCue.SoftBeep));
        await rig.Pump(TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(50));
        var sample = new VoiceSampleService(rig.Audio, new VoiceCueStyleService(new InMemorySettings()), rig.Registry,
            new CommandSpacingService(new InMemorySettings()), timeProvider: rig.Clock);
        var playing = sample.Handle(new PlayVoiceSampleCommand());
        for (var i = 0; i < 400 && !playing.IsCompleted; i++)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));
        }
        await Task.WhenAll(preview, playing).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(rig.Player.Effects.First().Cancelled, Is.True);
        Assert.That(rig.Player.OverlapDetected, Is.False);
    }

    [Test]
    public async Task ResumingWorkoutDuringSamplePauseCancelsThePendingCall()
    {
        var fixture = await CreatePausedWorkoutSample();
        await WaitForSamplePause(fixture.Rig, fixture.SampleTask);
        Assert.That(fixture.SampleTask.IsCompleted, Is.False, "the sample is waiting between calls");
        Assert.That(fixture.Rig.Control.Handle(new ResumeWorkoutCommand()), Is.True);
        await fixture.SampleTask.WaitAsync(TimeSpan.FromSeconds(5));
        await fixture.Rig.PumpUntilDone(fixture.WorkoutTask, TimeSpan.FromMinutes(1));
        Assert.That(fixture.Rig.Plays("low-kick").Count(), Is.EqualTo(1));
    }

    private static async Task<(ExecutionTestRig Rig, Task SampleTask, Task<WorkoutRunSummary> WorkoutTask)> CreatePausedWorkoutSample()
    {
        var rig = new ExecutionTestRig();
        var workout = WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.Drill("d", DrillExecutionMode.TimedSelfPacedRepetition, 20))]);
        var workoutTask = rig.Engine.Handle(new StartWorkoutCommand(workout));
        await rig.Pump(TimeSpan.FromSeconds(1));
        Assert.That(rig.Control.Handle(new PauseWorkoutCommand()), Is.True);
        var settings = new InMemorySettings();
        var sample = new VoiceSampleService(rig.Audio, new VoiceCueStyleService(settings), rig.Registry,
            new CommandSpacingService(settings), timeProvider: rig.Clock);
        return (rig, sample.Handle(new PlayVoiceSampleCommand()), workoutTask);
    }

    private static async Task WaitForSamplePause(ExecutionTestRig rig, Task sampleTask)
    {
        for (var i = 0; i < 100 && !rig.Plays("low-kick").Any(); i++)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));
        }
        await rig.Pump(TimeSpan.FromMilliseconds(500), TimeSpan.FromMilliseconds(50));
        Assert.That(sampleTask.IsCompleted, Is.False, "the sample is waiting between calls");
    }

    [Test]
    public async Task ResumingPausedWorkoutCancelsActivePreview()
    {
        var rig = new ExecutionTestRig();
        rig.Player.EffectDuration = TimeSpan.FromSeconds(2);
        var service = new CombinationCuePreviewService(rig.Audio, rig.Registry);
        var run = rig.Engine.Handle(new StartWorkoutCommand(WorkoutPlanFixtures.Workout(
            [WorkoutPlanFixtures.Round("r1", 20, 0, WorkoutPlanFixtures.Drill("d", DrillExecutionMode.TimedSelfPacedRepetition, 20))])));
        await rig.Pump(TimeSpan.FromSeconds(1));
        Assert.That(rig.Control.Handle(new PauseWorkoutCommand()), Is.True);
        var preview = service.Handle(new PreviewCombinationCueCommand(AudioEffectCue.SoftBeep));
        await rig.Pump(TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(50));
        Assert.That(rig.Control.Handle(new ResumeWorkoutCommand()), Is.True);
        await preview.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(rig.Player.Effects.Single().Cancelled, Is.True);
        await rig.PumpUntilDone(run, TimeSpan.FromMinutes(1));
        Assert.That(rig.Player.OverlapDetected, Is.False);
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
