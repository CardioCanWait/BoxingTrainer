using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Execution.Infrastructure;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Domain.UserData;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Execution;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Execution;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>Checks persisted combination cue choices and recovery from invalid saved values.</summary>
[TestFixture]
public sealed class CombinationCueSelectionTests
{
    [TestCase(TechniqueCueStyle.Names, new[] { "jab", "cross", "hook", "low-kick" })]
    [TestCase(TechniqueCueStyle.Numbers, new[] { "number-1", "number-2", "number-3", "low-kick" })]
    public async Task Sample_AnnouncesChangedCombinationInTheSavedStyle(TechniqueCueStyle cueStyle, string[] expected)
    {
        var style = new VoiceCueStyleService(new InMemorySettings());
        style.Handle(new SaveVoiceCueStyleCommand(cueStyle));
        var rig = new ExecutionTestRig();
        var sample = new VoiceSampleService(rig.Audio, style, rig.Registry, new CommandSpacingService(new InMemorySettings()), timeProvider: rig.Clock);

        var playing = sample.Handle(new PlayVoiceSampleCommand());
        for (var i = 0; i < 400 && !playing.IsCompleted; i++)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));
        }
        await playing.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(rig.Player.Plays.Select(p => p.Key.Name), Is.EqualTo(expected.Concat(expected).Append(expected[2])));
        Assert.That(rig.Player.Effects.Select(e => e.Cue), Is.EqualTo(new[] { AudioEffectCue.CombinationChange }));
        AssertPerformanceWait(rig, expected[0]);
    }

    private static void AssertPerformanceWait(ExecutionTestRig rig, string firstStrike)
    {
        var firstLowKick = rig.Plays("low-kick").First();
        var secondJab = rig.Plays(firstStrike).Skip(1).First();
        var expectedPerformanceWait = PureCommandSchedule.CombinationPerformWait(PureVoiceSample.Techniques,
            SkillLevel.Intermediate, PerformanceTimeMultiplier.DefaultPercent, 100);
        Assert.That(secondJab.Start - firstLowKick.End!.Value, Is.EqualTo(expectedPerformanceWait).Within(TimeSpan.FromMilliseconds(100)));
    }

    [Test]
    public async Task ChangingCueStyleDuringSample_KeepsBothCallsInTheirStartingStyle()
    {
        var style = new VoiceCueStyleService(new InMemorySettings());
        var rig = new ExecutionTestRig();
        var sample = new VoiceSampleService(rig.Audio, style, rig.Registry, new CommandSpacingService(new InMemorySettings()), timeProvider: rig.Clock);
        var playing = sample.Handle(new PlayVoiceSampleCommand());
        await rig.Pump(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));
        style.Handle(new SaveVoiceCueStyleCommand(TechniqueCueStyle.Numbers));
        for (var i = 0; i < 400 && !playing.IsCompleted; i++)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));
        }
        await playing.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(rig.Player.Plays.Select(p => p.Key.Name), Is.EqualTo(new[] { "jab", "cross", "hook", "low-kick", "jab", "cross", "hook", "low-kick", "hook" }));
    }

    [Test]
    public async Task SampleUsesTheSelectedEffectBeforeTheExtendedCall()
    {
        var settings = new InMemorySettings();
        new CombinationCueSelectionService(settings).Handle(new SelectCombinationCueCommand(AudioEffectCue.SimpleReload));
        var spacing = new CommandSpacingService(settings);
        var rig = ExecutionTestRig.WithVoiceSettings(spacing, new VoiceSpeedService(settings), settings);
        rig.Player.EffectDuration = PureAudioEffect.Duration(AudioEffectCue.SimpleReload);
        var sample = new VoiceSampleService(rig.Audio, new VoiceCueStyleService(settings), rig.Registry, spacing, timeProvider: rig.Clock);
        var playing = sample.Handle(new PlayVoiceSampleCommand());
        for (var i = 0; i < 400 && !playing.IsCompleted; i++)
        {
            await rig.Pump(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(50));
        }
        await playing.WaitAsync(TimeSpan.FromSeconds(5));
        var effect = rig.Player.Effects.Single();
        Assert.That(effect.Cue, Is.EqualTo(AudioEffectCue.SimpleReload));
        Assert.That(effect.End, Is.LessThanOrEqualTo(rig.Plays("jab").Skip(1).First().Start));
        Assert.That(rig.Player.Plays.Select(p => p.Key.Name), Is.EqualTo(new[] { "jab", "cross", "hook", "low-kick", "jab", "cross", "hook", "low-kick", "hook" }));
    }

    [Test]
    public void SelectionPersistsAndInvalidValueFallsBack()
    {
        var settings = new InMemorySettings();
        var selection = new CombinationCueSelectionService(settings);
        Assert.That(selection.Selected, Is.EqualTo(AudioEffectCue.CombinationChange));
        foreach (var cue in Enum.GetValues<AudioEffectCue>())
        {
            selection.Handle(new SelectCombinationCueCommand(cue));
            Assert.That(new CombinationCueSelectionService(settings).Selected, Is.EqualTo(cue));
        }
        settings.SetInt("VoiceCues.CombinationEffect", 999);
        Assert.That(selection.Selected, Is.EqualTo(AudioEffectCue.CombinationChange));
    }
}
