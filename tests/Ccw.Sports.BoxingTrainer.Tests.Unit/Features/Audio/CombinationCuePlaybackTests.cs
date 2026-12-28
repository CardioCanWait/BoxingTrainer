using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;
using static Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio.AudioTestManifests;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>Checks that previews do not select a sound and announcements use the saved sound and duration.</summary>
[TestFixture]
public sealed class CombinationCuePlaybackTests
{
    [Test]
    public async Task PreviewDoesNotChangeSelectionAndAnnouncementUsesSavedEffect()
    {
        var (selection, clock, player, audio) = CreatePlayback();

        await audio.Handle(new EnqueueAudioEffectCommand(AudioEffectCue.ElectronicBeep), CancellationToken.None);
        Assert.That(selection.Selected, Is.EqualTo(AudioEffectCue.SimpleReload));
        Assert.That(audio.CombinationEffectDuration, Is.EqualTo(PureAudioEffect.Duration(AudioEffectCue.SimpleReload)));
        var announcement = audio.Handle(new EnqueueAudioCueCommand([Technique("jab")], PlayCombinationChangeEffect: true), CancellationToken.None);
        await clock.AdvanceAsync(TimeSpan.FromSeconds(2));
        await announcement.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(player.Effects.Select(e => e.Cue), Is.EqualTo(new[] { AudioEffectCue.ElectronicBeep, AudioEffectCue.SimpleReload }));
        Assert.That(player.Effects.Last().End, Is.LessThanOrEqualTo(player.Plays.Single().Start));
    }
    private static (CombinationCueSelectionService Selection, VirtualAudioClock Clock, MockAudioPlayer Player, AudioInstructionService Audio) CreatePlayback()
    {
        var settings = new InMemorySettings();
        var selection = new CombinationCueSelectionService(settings);
        selection.Handle(new SelectCombinationCueCommand(AudioEffectCue.SimpleReload));
        var clock = new VirtualAudioClock();
        var manifest = Basic();
        var player = new MockAudioPlayer(manifest, clock);
        var manifests = Substitute.For<IAudioManifestPort>();
        manifests.GetManifestAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(_ => ValueTask.FromResult(manifest));
        var audio = new AudioInstructionService(player, manifests, clock, null, selection);

        return (selection, clock, player, audio);
    }
}
