using System.Text.Json;
using Ccw.Sports.BoxingTrainer.Domain.Audio;
using Ccw.Sports.BoxingTrainer.Ports.Contracts.Driven;
using Ccw.Sports.BoxingTrainer.Primitives.Features.Audio;

namespace Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.Audio.Infrastructure;

/// <summary>
/// Supplies the active bundled voice pack's semantic fragment timings. It reads the pack identity, locale, keys and measured timing from the
/// bundled manifest; the player receives the opaque pack identity and separately uses the manifest's validated asset folder through <see cref="PureVoicePackLayout"/>.
/// </summary>
public sealed class BundledVoicePackAudioManifestAdapter : IAudioManifestPort
{
    private const string ManifestResourceName = "Ccw.Sports.BoxingTrainer.Adapters.Driven.Features.Audio.Resources.audio-manifest.json";
    private static readonly Lazy<AudioManifest> Manifest = new(ReadManifest);

    /// <inheritdoc />
    public ValueTask<AudioManifest> GetManifestAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(Manifest.Value);
    }

    private static AudioManifest ReadManifest()
    {
        using var stream = typeof(BundledVoicePackAudioManifestAdapter).Assembly.GetManifestResourceStream(ManifestResourceName)
            ?? throw new InvalidOperationException($"Bundled voice manifest resource '{ManifestResourceName}' is missing.");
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

        return new AudioManifest(voiceId, locale, entries, assetFolder);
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

        return KeyValuePair.Create(new AudioFragmentKey(category, value[(separator + 1)..]), timing);
    }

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
