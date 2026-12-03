using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.Audio.Infrastructure;

/// <summary>
/// Supplies the bundled voice packs and their semantic fragment timings. Every <c>audio-manifest.json</c> under the voice packs folder is embedded in this
/// assembly, so adding a pack's folder makes it appear in the list. It reads each pack's identity, speaker, locale, keys and measured timing from its
/// manifest; the player receives the opaque pack identity and separately uses the manifest's validated asset folder through <see cref="PureVoicePackLayout"/>.
/// </summary>
public sealed class BundledVoicePackAudioManifestAdapter : IAudioManifestPort
{
    private const string ResourcePrefix = "VoicePacks.";
    private const string ResourceSuffix = "audio-manifest.json";
    private static readonly Lazy<IReadOnlyList<(VoicePackInfo Voice, AudioManifest Manifest)>> Packs = new(ReadPacks);

    /// <inheritdoc />
    public ValueTask<IReadOnlyList<VoicePackInfo>> ListVoicesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult<IReadOnlyList<VoicePackInfo>>([.. Packs.Value.Select(pack => pack.Voice)]);
    }

    /// <inheritdoc />
    public ValueTask<AudioManifest> GetManifestAsync(string? voiceId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var chosen = Packs.Value.FirstOrDefault(pack => string.Equals(pack.Voice.VoiceId, voiceId, StringComparison.Ordinal));
        return ValueTask.FromResult(chosen.Manifest ?? Packs.Value[0].Manifest);
    }

    private static IReadOnlyList<(VoicePackInfo Voice, AudioManifest Manifest)> ReadPacks()
    {
        var packs = typeof(BundledVoicePackAudioManifestAdapter).Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal) && name.EndsWith(ResourceSuffix, StringComparison.Ordinal))
            .Select(ReadPack)
            .OrderBy(pack => pack.Voice.VoiceId, StringComparer.Ordinal)
            .ToList();
        return packs.Count > 0 ? packs : throw new InvalidOperationException("No bundled voice manifest resource was found.");
    }

    private static (VoicePackInfo Voice, AudioManifest Manifest) ReadPack(string resourceName)
    {
        using var stream = typeof(BundledVoicePackAudioManifestAdapter).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Bundled voice manifest resource '{resourceName}' is missing.");
        using var document = JsonDocument.Parse(stream);

        var root = document.RootElement;
        var voiceId = RequiredString(root, "voiceId");
        var assetFolder = RequiredString(root, "assetFolder");
        if (!PureVoicePackLayout.IsSafeAssetFolder(assetFolder))
        {
            throw new JsonException($"Voice manifest asset folder '{assetFolder}' is not a safe locale/person folder.");
        }

        var locale = RequiredString(root, "locale");
        var entries = root.GetProperty("fragments")
            .EnumerateArray()
            .Select(ReadEntry)
            .ToArray();

        return (new VoicePackInfo(voiceId, RequiredString(root, "speaker"), locale), new AudioManifest(voiceId, locale, entries, assetFolder));
    }

    private static KeyValuePair<AudioFragmentKey, AudioFragmentTiming> ReadEntry(JsonElement item)
    {
        var value = RequiredString(item, "key");
        var separator = value.IndexOf('.');
        if (separator <= 0 || separator == value.Length - 1 || value.IndexOf('.', separator + 1) >= 0)
        {
            throw new JsonException($"Voice manifest fragment key '{value}' must have category.name form.");
        }

        var category = value[..separator] switch
        {
            "technique" => AudioFragmentCategory.Technique,
            "instruction" => AudioFragmentCategory.Instruction,
            "duration" => AudioFragmentCategory.Duration,
            "transition" => AudioFragmentCategory.Transition,
            "feedback" => AudioFragmentCategory.Feedback,
            _ => throw new JsonException($"Voice manifest fragment category '{value[..separator]}' is not supported."),
        };

        var timing = new AudioFragmentTiming(
            TimeSpan.FromMilliseconds(RequiredInt32(item, "durationMs")),
            TimeSpan.FromMilliseconds(RequiredInt32(item, "leadingSilenceMs")),
            TimeSpan.FromMilliseconds(RequiredInt32(item, "trailingSilenceMs")));

        return KeyValuePair.Create(new AudioFragmentKey(category, value[(separator + 1)..], ReadTone(item)), timing);
    }

    private static VoiceTone? ReadTone(JsonElement item) => !item.TryGetProperty("tone", out var tone)
        ? null
        : tone.GetString() switch
        {
            "calm" => VoiceTone.Calm,
            "motivating" => VoiceTone.Motivating,
            "command" => VoiceTone.Command,
            var other => throw new JsonException($"Voice manifest tone '{other}' is not supported."),
        };

    private static string RequiredString(JsonElement element, string propertyName)
    {
        var value = element.GetProperty(propertyName).GetString();
        return string.IsNullOrWhiteSpace(value)
            ? throw new JsonException($"Voice manifest property '{propertyName}' must be a non-blank string.")
            : value;
    }

    private static int RequiredInt32(JsonElement element, string propertyName)
    {
        var value = element.GetProperty(propertyName).GetInt32();
        return value >= 0
            ? value
            : throw new JsonException($"Voice manifest property '{propertyName}' must not be negative.");
    }
}
