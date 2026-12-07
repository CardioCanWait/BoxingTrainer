using System.Security.Cryptography;
using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Domain.Techniques;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;
using NUnit.Framework;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Features.Audio;

/// <summary>
/// Checks the repository's voice data against itself and the app: the tone files in <c>voice-generation</c> name what is recorded, each voice's index in
/// <c>src/VoicePacks</c> says what the app has, and the files in the MAUI raw assets are what it plays.
/// </summary>
[TestFixture]
public sealed class VoicePackCoverageTests
{
    private static readonly VoiceTone[] Tones = Enum.GetValues<VoiceTone>();

    private static readonly string Root = FindRepositoryRoot();

    private sealed record Voice(string Folder, string AssetFolder, bool IsDefault, bool Incomplete, bool Records);

    private static IReadOnlyList<Voice> Voices()
    {
        var voices = new List<Voice>();
        foreach (var path in Directory.GetFiles(Path.Combine(Root, "voice-generation"), "voice.json", SearchOption.AllDirectories))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var root = document.RootElement;
            voices.Add(new Voice(Path.GetDirectoryName(path)!, root.GetProperty("assetFolder").GetString()!, root.GetProperty("isDefault").GetBoolean(),
                root.GetProperty("incomplete").GetBoolean(), root.GetProperty("recordNewPhrases").GetBoolean()));
        }

        return voices;
    }

    private static (string Instruction, Dictionary<string, string[]> Phrases) ToneFile(string locale, VoiceTone tone)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "voice-generation", locale, "tones", tone.ToString().ToLowerInvariant() + ".json")));
        var phrases = document.RootElement.GetProperty("phrases").EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.EnumerateArray().Select(w => w.GetString()!).ToArray());
        return (document.RootElement.GetProperty("instruction").GetString()!, phrases);
    }

    private static IReadOnlyList<(string Key, string Tone, int Take, string Hash)> Index(Voice voice)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "src", "VoicePacks", voice.AssetFolder, "audio-manifest.json")));
        return
        [
            .. document.RootElement.GetProperty("fragments").EnumerateArray().Select(f =>
                (f.GetProperty("key").GetString()!, f.GetProperty("tone").GetString()!, f.GetProperty("take").GetInt32(), f.GetProperty("sha256").GetString()!)),
        ];
    }

    private static string AssetRoot(Voice voice) =>
        Path.Combine(Root, "src", "Ccw.Sports.BoxingTrainer.Maui", "Resources", "Raw", PureVoicePackLayout.RootFolder, voice.AssetFolder);

    [Test]
    public void EveryCompleteVoice_HasEveryTonePhraseAndWording()
    {
        var complete = Voices().Where(v => !v.Incomplete).ToList();
        Assert.That(complete, Is.Not.Empty);

        Assert.Multiple(() =>
        {
            foreach (var voice in complete)
            {
                var locale = voice.AssetFolder.Split('/')[0];
                var expected = Tones.SelectMany(tone => ToneFile(locale, tone).Phrases.SelectMany(p =>
                    Enumerable.Range(1, p.Value.Length).Select(take => $"{p.Key}@{tone.ToString().ToLowerInvariant()}#{take}")));

                Assert.That(Index(voice).Select(e => $"{e.Key}@{e.Tone}#{e.Take}"), Is.EquivalentTo(expected), voice.AssetFolder);
            }
        });
    }

    [Test]
    public void ExactlyOneVoice_IsTheDefaultAndItIsComplete() =>
        Assert.That(Voices().Where(v => v.IsDefault).Select(v => v.Incomplete), Is.EqualTo(new[] { false }));

    /// <summary>The app reads only the indexes, so they must be the same voices with the same default as the voice folders say.</summary>
    [Test]
    public void TheIndexes_AreThoseOfTheVoicesAndAgreeOnTheDefault()
    {
        var packs = Path.Combine(Root, "src", "VoicePacks");
        var indexed = Directory.GetFiles(packs, "audio-manifest.json", SearchOption.AllDirectories).Select(path =>
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            return (Path.GetRelativePath(packs, Path.GetDirectoryName(path)!).Replace(Path.DirectorySeparatorChar, '/'),
                document.RootElement.TryGetProperty("isDefault", out var isDefault) && isDefault.GetBoolean());
        });

        Assert.That(indexed, Is.EquivalentTo(Voices().Select(v => (v.AssetFolder, v.IsDefault))));
    }

    [Test]
    public void EveryIndex_MatchesItsFiles()
    {
        Assert.Multiple(() =>
        {
            foreach (var voice in Voices())
            {
                var root = AssetRoot(voice);
                var indexed = Index(voice).ToDictionary(e => $"{e.Tone}/{e.Key.Replace('.', '/')}/{e.Take}.mp3", e => e.Hash);
                var files = Directory.GetFiles(root, "*.mp3", SearchOption.AllDirectories)
                    .ToDictionary(f => Path.GetRelativePath(root, f).Replace(Path.DirectorySeparatorChar, '/'), f => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(f))));

                Assert.That(files, Is.EquivalentTo(indexed), voice.AssetFolder);
            }
        });
    }

    [Test]
    public void EveryRecordingOfARecordingVoice_WasRequestedWithTheInstructionOfItsToneAndItsWording()
    {
        var recording = Voices().Where(v => v.Records).ToList();
        Assert.That(recording, Is.Not.Empty);

        Assert.Multiple(() =>
        {
            foreach (var voice in recording)
            {
                var locale = voice.AssetFolder.Split('/')[0];
                using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(voice.Folder, "generation-manifest.json")));
                var requested = document.RootElement.GetProperty("recordings").EnumerateObject()
                    .ToDictionary(r => r.Name, r => r.Value.GetProperty("request_input").GetString());
                var expected = new Dictionary<string, string?>();
                foreach (var tone in Tones)
                {
                    var (instruction, phrases) = ToneFile(locale, tone);
                    foreach (var (key, wordings) in phrases)
                    {
                        for (var take = 1; take <= wordings.Length; take++)
                        {
                            expected[$"{tone.ToString().ToLowerInvariant()}/{key.Replace('.', '/')}/{take}.mp3"] = $"[{instruction}] {wordings[take - 1]}";
                        }
                    }
                }

                Assert.That(requested, Is.EquivalentTo(expected), voice.Folder);
            }
        });
    }

    /// <summary>What the app can say in each tone, derived from its own vocabulary, so a new technique or line cannot be forgotten in the tone files.</summary>
    [Test]
    public void ToneFiles_CoverEverythingTheAppCanSay()
    {
        static string Id(AudioFragmentKey key) => key.Value;
        static AudioFragmentKey Technique(string name) => new(AudioFragmentCategory.Technique, name);
        static AudioFragmentKey Duration(string name) => new(AudioFragmentCategory.Duration, name);

        var warmUp = TechniqueCatalog.Default.All.Where(t => t.Category == TechniqueCategory.WarmUp).Select(t => Technique(t.Id)).ToList();
        var coolDown = TechniqueCatalog.Default.All.Where(t => t.Category == TechniqueCategory.CoolDown).Select(t => Technique(t.Id)).ToList();
        var inRounds = TechniqueCatalog.Default.All
            .Where(t => t.Category is not (TechniqueCategory.WarmUp or TechniqueCategory.CoolDown) && !PureSpokenTechniques.IsSided(t.Id))
            .Select(t => Technique(t.Id))
            .Concat(PureAudioVocabulary.SpokenVariantKeys());
        // Everything but the techniques may be said somewhere; the tone table decides in which tone a round says it.
        var lines = PureAudioVocabulary.FixedKeys();
        var exerciseCalls = new[] { CoachLine.ThirtySecondsStart, CoachLine.TwentySecondsLeft, CoachLine.TenSecondsLeft, CoachLine.Breathe }.Select(PureCoachLines.Key).ToList();

        var energetic = inRounds
            .Concat(PureAudioVocabulary.MiddleRoundKeys())
            .Concat(lines.Where(k => k.Category is AudioFragmentCategory.Duration or AudioFragmentCategory.Instruction
                && PureCoachTone.For(k, CoachMoment.Round) == VoiceTone.Energetic))
            .Concat(new[] { AudioTransitionCue.RoundStart, AudioTransitionCue.RoundEnd }.Select(PureAudioVocabulary.ForTransition))
            .Concat(new[] { CoachLine.TenSecondsLeft, CoachLine.Finisher, CoachLine.ThirtySecondsStart }.Select(PureCoachLines.Key));
        var normal = warmUp
            .Concat(lines.Where(k => k.Category == AudioFragmentCategory.Feedback))
            .Concat(Enum.GetValues<CoachLine>().Where(l => l != CoachLine.Finisher).Select(PureCoachLines.Key))
            .Concat(new[] { AudioTransitionCue.GetReady, AudioTransitionCue.WorkoutComplete, AudioTransitionCue.RoundEnd }.Select(PureAudioVocabulary.ForTransition))
            .Concat([Duration("20-seconds"), Duration("30-seconds")])
            .Concat(PureWarmUpExplanation.AllKeys());
        var relaxing = coolDown
            .Concat(exerciseCalls)
            .Concat(new[] { AudioFeedbackCue.SlowingDown, AudioFeedbackCue.SpeedingUp }.Select(PureAudioVocabulary.ForFeedback))
            .Append(Duration("30-seconds"));

        Assert.Multiple(() =>
        {
            Assert.That(ToneFile("en-us", VoiceTone.Energetic).Phrases.Keys, Is.SupersetOf(energetic.Select(Id).Distinct()), "energetic");
            Assert.That(ToneFile("en-us", VoiceTone.Normal).Phrases.Keys, Is.SupersetOf(normal.Select(Id).Distinct()), "normal");
            Assert.That(ToneFile("en-us", VoiceTone.Relaxing).Phrases.Keys, Is.SupersetOf(relaxing.Select(Id).Distinct()), "relaxing");
        });
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); directory is not null; directory = directory.Parent)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "voice-generation")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Could not locate the BoxingTrainer repository root from the test output directory.");
    }
}
