using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Commands;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Queries;
using Ccw.Sports.BoxingTrainer.Application.Features.Audio.Services;
using Ccw.Sports.BoxingTrainer.Application.Features.Preferences.Services;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Features.UserData;
using Ccw.Sports.BoxingTrainer.Tests.Unit.Support;
using NSubstitute;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>Which voice and wording the scheduler speaks a line with.</summary>
[TestFixture]
public sealed class CoachVoiceChoiceTests
{
    private static readonly AudioFragmentKey Line = AudioTestManifests.Technique("jab");

    private static AudioManifest Voice(string id, params (AudioFragmentKey Key, int Milliseconds)[] fragments) =>
        new(id, "en-US", fragments.Select(f => KeyValuePair.Create(f.Key, new AudioFragmentTiming(TimeSpan.FromMilliseconds(f.Milliseconds)))));

    private static (AudioInstructionService Service, List<(string Voice, AudioFragmentKey Key)> Played) Rig(AudioManifest chosen, AudioManifest fallback)
    {
        var manifests = Substitute.For<IAudioManifestPort>();
        manifests.GetManifestAsync(null, Arg.Any<CancellationToken>()).Returns(ValueTask.FromResult(fallback));
        manifests.GetManifestAsync(chosen.VoiceId, Arg.Any<CancellationToken>()).Returns(ValueTask.FromResult(chosen));
        manifests.ListVoicesAsync(Arg.Any<CancellationToken>()).Returns(ValueTask.FromResult<IReadOnlyList<VoicePackInfo>>(
            [new(fallback.VoiceId, "Default", "en-US"), new(chosen.VoiceId, "Chosen", "en-US")]));
        var played = new List<(string, AudioFragmentKey)>();
        var player = Substitute.For<IAudioPlayerPort>();
        player.PlayAsync(Arg.Any<AudioManifest>(), Arg.Any<AudioFragmentKey>(), Arg.Any<double>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            played.Add((call.Arg<AudioManifest>().VoiceId, call.Arg<AudioFragmentKey>()));
            return Task.CompletedTask;
        });
        var settings = new InMemorySettings();
        var selection = new VoiceSelectionService(settings, manifests);
        selection.Handle(new SelectVoiceCommand(chosen.VoiceId)).GetAwaiter().GetResult();
        return (new AudioInstructionService(player, manifests, TimeProvider.System, selection), played);
    }

    [Test]
    public async Task ALineTheChosenVoiceLacksInTheTone_IsSpokenByTheDefaultVoiceInThatTone()
    {
        var chosen = Voice("chosen", (Line.WithTone(VoiceTone.Energetic), 400));
        var fallback = Voice("default", (Line.WithTone(VoiceTone.Energetic), 400), (Line.WithTone(VoiceTone.Normal), 600));
        var (service, played) = Rig(chosen, fallback);

        await service.Handle(new EnqueueAudioCueCommand([Line.WithTone(VoiceTone.Energetic), Line.WithTone(VoiceTone.Normal)]), CancellationToken.None);
        var normal = await service.Handle(new EstimateCueQuery([Line.WithTone(VoiceTone.Normal)]), CancellationToken.None);
        var energetic = await service.Handle(new EstimateCueQuery([Line.WithTone(VoiceTone.Energetic)]), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(played.Select(p => (p.Voice, p.Key.Tone)), Is.EqualTo(new[] { ("chosen", (VoiceTone?)VoiceTone.Energetic), ("default", VoiceTone.Normal) }));
            Assert.That(normal - energetic, Is.EqualTo(TimeSpan.FromMilliseconds(200)), "timed by the voice that speaks it");
        });
    }

    [Test]
    public async Task SeveralTakes_AreNeverRepeatedInARow()
    {
        var normal = Line.WithTone(VoiceTone.Normal);
        var voice = Voice("only", (normal.WithTake(1), 400), (normal.WithTake(2), 400), (normal.WithTake(3), 400));
        var (service, played) = Rig(voice, voice);

        for (var i = 0; i < 12; i++)
        {
            await service.Handle(new EnqueueAudioCueCommand([normal]), CancellationToken.None);
        }

        var takes = played.Select(p => p.Key.Take).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(takes.Zip(takes.Skip(1)), Has.None.Matches<(int? First, int? Second)>(p => p.First == p.Second));
            Assert.That(takes.Distinct().Count(), Is.GreaterThan(1));
        });
    }

    [TestCase(400, 2)]
    [TestCase(900, 1)]
    public async Task ATakeChosenTwiceBeforeItsCuePlays_IsSwappedOnlyForOneThatIsNoLonger(int otherTake, int expectedSecond)
    {
        var normal = Line.WithTone(VoiceTone.Normal);
        var voice = Voice("only", (normal.WithTake(1), 400), (normal.WithTake(2), otherTake));
        var (service, played) = Rig(voice, voice);

        await service.Handle(new EnqueueAudioCueCommand([normal.WithTake(1)]), CancellationToken.None);
        await service.Handle(new EnqueueAudioCueCommand([normal.WithTake(1)]), CancellationToken.None);

        Assert.That(played.Select(p => p.Key.Take), Is.EqualTo(new int?[] { 1, expectedSecond }));
    }

    [Test]
    public async Task AChosenTake_IsTheOnePlayed()
    {
        var normal = Line.WithTone(VoiceTone.Normal);
        var voice = Voice("only", (normal.WithTake(1), 400), (normal.WithTake(2), 900));
        var (service, played) = Rig(voice, voice);

        var chosen = await service.Handle(new ChooseTakesQuery([normal]), CancellationToken.None);
        await service.Handle(new EnqueueAudioCueCommand(chosen), CancellationToken.None);

        Assert.That(played.Single().Key, Is.EqualTo(chosen[0]));
    }
}
