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

    private static (string Instruction, Dictionary<string, string[]> Phrases, Dictionary<string, string> PhraseInstructions) ToneFile(string locale, VoiceTone tone)
    {
        var tonesFolder = Path.Combine(Root, "voice-generation", locale, "tones");
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(tonesFolder, tone.ToString().ToLowerInvariant() + ".json")));
        var phrases = document.RootElement.GetProperty("phrases").EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.EnumerateArray().Select(w => w.GetString()!).ToArray());
        var instructionSets = document.RootElement.TryGetProperty("instruction_sets", out var sets)
            ? sets.EnumerateObject().ToDictionary(s => s.Name, s => File.ReadAllText(Path.Combine(tonesFolder, s.Value.GetString()!)).Trim())
            : new Dictionary<string, string>();
        var phraseInstructions = document.RootElement.TryGetProperty("phrase_instruction_sets", out var phrasesWithInstructions)
            ? phrasesWithInstructions.EnumerateObject().ToDictionary(p => p.Name, p => instructionSets[p.Value.GetString()!])
            : new Dictionary<string, string>();
        return (document.RootElement.GetProperty("instruction").GetString()!, phrases, phraseInstructions);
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

    private static void AssertSplitRecordingMatchesSource(Voice voice, string file, string expectedRequestInput, string expectedWording, JsonElement recording, JsonElement splitSource)
    {
        var sourceFile = Path.Combine(voice.Folder, splitSource.GetProperty("sourceFile").GetString()!);
        var sourceMetadataPath = $"{sourceFile}.metadata.json";
        var splitManifestPath = Path.Combine(voice.Folder, splitSource.GetProperty("splitManifest").GetString()!);
        Assert.That(splitSource.TryGetProperty("configuredRequestInput", out _), Is.True, $"{voice.Folder}/{file} configured request must exist");
        var configuredRequestInput = splitSource.GetProperty("configuredRequestInput");
        Assert.That(configuredRequestInput.ValueKind, Is.EqualTo(JsonValueKind.String), $"{voice.Folder}/{file} configured request must be a string");
        Assert.That(configuredRequestInput.GetString(), Is.EqualTo(expectedRequestInput), $"{voice.Folder}/{file} configured request");
        Assert.That(File.Exists(sourceMetadataPath), Is.True, sourceMetadataPath);
        Assert.That(File.Exists(splitManifestPath), Is.True, splitManifestPath);
        Assert.That(File.Exists(sourceFile), Is.True, sourceFile);
        using var sourceMetadata = JsonDocument.Parse(File.ReadAllText(sourceMetadataPath));
        using var splitManifest = JsonDocument.Parse(File.ReadAllText(splitManifestPath));
        var sourceGenerationId = splitSource.GetProperty("sourceGenerationId").GetString();
        Assert.That(sourceMetadata.RootElement.GetProperty("generation_id").GetString(), Is.EqualTo(sourceGenerationId), $"{voice.Folder}/{file}");
        Assert.That(splitManifest.RootElement.GetProperty("sourceGenerationId").GetString(), Is.EqualTo(sourceGenerationId), $"{voice.Folder}/{file}");
        Assert.That(sourceMetadata.RootElement.GetProperty("text").GetString(), Is.EqualTo(splitManifest.RootElement.GetProperty("spokenText").GetString()), $"{voice.Folder}/{file} source text");
        var sourceInstructions = sourceMetadata.RootElement.GetProperty("instructions").GetString();
        Assert.That(sourceInstructions, Is.Not.Null.And.Not.Empty, $"{voice.Folder}/{file} source instructions");
        Assert.That(sourceInstructions, Is.EqualTo(splitManifest.RootElement.GetProperty("sourceInstructions").GetString()), $"{voice.Folder}/{file} source instructions");
        var instructionsHash = Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(sourceInstructions!)));
        Assert.That(instructionsHash, Is.EqualTo(splitManifest.RootElement.GetProperty("sourceInstructionsSha256").GetString()), $"{voice.Folder}/{file} source instructions hash");
        var sourceHash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(sourceFile)));
        Assert.That(sourceHash, Is.EqualTo(splitManifest.RootElement.GetProperty("sourceSha256").GetString()), $"{voice.Folder}/{file} take hash");
        Assert.That(recording.GetProperty("request_input").GetString(), Is.EqualTo(sourceMetadata.RootElement.GetProperty("request_input").GetString()), $"{voice.Folder}/{file}");
        Assert.That(recording.GetProperty("model").GetString(), Is.EqualTo(sourceMetadata.RootElement.GetProperty("model").GetString()), $"{voice.Folder}/{file}");
        Assert.That(recording.GetProperty("voice").GetString(), Is.EqualTo(sourceMetadata.RootElement.GetProperty("voice").GetString()), $"{voice.Folder}/{file}");
        Assert.That(recording.GetProperty("locale").GetString(), Is.EqualTo(sourceMetadata.RootElement.GetProperty("locale").GetString()), $"{voice.Folder}/{file}");
        Assert.That(recording.GetProperty("responseFormat").GetString(), Is.EqualTo(sourceMetadata.RootElement.GetProperty("response_format").GetString()), $"{voice.Folder}/{file}");
        Assert.That(recording.GetProperty("text").GetString(), Is.EqualTo(expectedWording), $"{voice.Folder}/{file} wording");

        var cueKey = recording.GetProperty("key").GetString();
        var splitFile = splitSource.GetProperty("splitFile").GetString();
        var clip = splitManifest.RootElement.GetProperty("clips").EnumerateArray()
            .SingleOrDefault(c => c.GetProperty("cueKey").GetString() == cueKey && c.GetProperty("file").GetString() == splitFile);
        Assert.That(clip.ValueKind, Is.Not.EqualTo(JsonValueKind.Undefined), $"{voice.Folder}/{file} split clip");
        Assert.That(clip.GetProperty("spokenText").GetString(), Is.EqualTo(expectedWording), $"{voice.Folder}/{file} split wording");
        var splitAudioPath = Path.Combine(Path.GetDirectoryName(splitManifestPath)!, splitFile!);
        var recordedAudioPath = Path.Combine(voice.Folder, "generation-source", file);
        Assert.That(File.Exists(splitAudioPath), Is.True, splitAudioPath);
        Assert.That(File.Exists(recordedAudioPath), Is.True, recordedAudioPath);
        var splitHash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(splitAudioPath)));
        var recordedHash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(recordedAudioPath)));
        Assert.That(splitHash, Is.EqualTo(clip.GetProperty("sha256").GetString()), $"{voice.Folder}/{file} split hash");
        Assert.That(recordedHash, Is.EqualTo(splitHash), $"{voice.Folder}/{file} source hash");
    }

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

        foreach (var voice in recording)
        {
            var locale = voice.AssetFolder.Split('/')[0];
            using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(voice.Folder, "generation-manifest.json")));
            var recordings = document.RootElement.GetProperty("recordings").EnumerateObject()
                .ToDictionary(r => r.Name, r => r.Value);
            var expected = new Dictionary<string, string?>();
            var expectedWording = new Dictionary<string, string>();
            foreach (var tone in Tones)
            {
                var (instruction, phrases, phraseInstructions) = ToneFile(locale, tone);
                foreach (var (key, wordings) in phrases)
                {
                    for (var take = 1; take <= wordings.Length; take++)
                    {
                        var file = $"{tone.ToString().ToLowerInvariant()}/{key.Replace('.', '/')}/{take}.mp3";
                        expected[file] = $"[{phraseInstructions.GetValueOrDefault(key, instruction)}] {wordings[take - 1]}";
                        expectedWording[file] = wordings[take - 1];
                    }
                }
            }

            Assert.That(recordings.Keys, Is.EquivalentTo(expected.Keys), voice.Folder);
            foreach (var (file, requestInput) in expected)
            {
                var recordingEntry = recordings[file];
                if (!recordingEntry.TryGetProperty("splitSource", out var splitSource))
                {
                    Assert.That(recordingEntry.GetProperty("request_input").GetString(), Is.EqualTo(requestInput), $"{voice.Folder}/{file}");
                    continue;
                }
                AssertSplitRecordingMatchesSource(voice, file, requestInput!, expectedWording[file], recordingEntry, splitSource);
            }
        }
    }

    /// <summary>The long warm-up explanations are packaged at half the bitrate of the workout cues, to keep the package small.</summary>
    [Test]
    public void OnlyTheExplanations_ArePackagedAtTheLowerBitrate()
    {
        // Size over length is the bitrate plus a little container overhead, so this separates 48 from 96 kbps.
        const double BetweenTheTwoKilobitsPerSecond = 72;
        var explanations = PureWarmUpExplanation.Parts().Select(k => k.Value).ToHashSet();

        Assert.Multiple(() =>
        {
            foreach (var voice in Voices().Where(v => v.Records))
            {
                using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "src", "VoicePacks", voice.AssetFolder, "audio-manifest.json")));
                foreach (var fragment in document.RootElement.GetProperty("fragments").EnumerateArray())
                {
                    var key = fragment.GetProperty("key").GetString()!;
                    var file = $"{fragment.GetProperty("tone").GetString()}/{key.Replace('.', '/')}/{fragment.GetProperty("take").GetInt32()}.mp3";
                    var kilobitsPerSecond = new FileInfo(Path.Combine(AssetRoot(voice), file)).Length * 8.0 / fragment.GetProperty("durationMs").GetInt32();

                    Assert.That(kilobitsPerSecond < BetweenTheTwoKilobitsPerSecond, Is.EqualTo(explanations.Contains(key)), $"{voice.AssetFolder}/{file}");
                }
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
