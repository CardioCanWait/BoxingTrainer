using System.Collections.Frozen;
using Ccw.Sports.BoxingTrainer.Domain.Workouts;

namespace Ccw.Sports.BoxingTrainer.Domain.Audio;

/// <summary>
/// Describes one voice pack: which semantic fragments it can speak and how long each takes. It deliberately carries
/// no file names, URLs or formats; the platform audio adapter resolves a <see cref="AudioFragmentKey"/> to whatever
/// storage the voice pack uses. The manifest is immutable and snapshots its entries, so the scheduler can rely on it
/// while a newer pack is being downloaded. <see cref="FindMissing"/> tells tooling which required keys a pack lacks.
/// A line may be recorded in several tones and, within a tone, in several takes (wordings). A pack can speak a line when it has any recording of it:
/// <see cref="TryResolve"/> picks the one closest to what is asked for, and <see cref="Takes"/> lists the wordings to choose from.
/// </summary>
public sealed class AudioManifest
{
    private readonly FrozenDictionary<AudioFragmentKey, AudioFragmentTiming> _entries;
    private readonly FrozenDictionary<AudioFragmentKey, AudioFragmentKey[]> _takes;

    /// <summary>Creates a manifest for a voice pack identified by <paramref name="voiceId"/> and BCP-47 <paramref name="locale"/>.</summary>
    public AudioManifest(string voiceId, string locale, IEnumerable<KeyValuePair<AudioFragmentKey, AudioFragmentTiming>> entries, string? assetFolder = null)
    {
        VoiceId = Guard.NotBlank(voiceId, nameof(voiceId));
        Locale = ValidateLocale(locale);
        AssetFolder = Guard.NotBlank(assetFolder ?? voiceId, nameof(assetFolder));
        ArgumentNullException.ThrowIfNull(entries);

        var map = new Dictionary<AudioFragmentKey, AudioFragmentTiming>();
        foreach (var (key, timing) in entries)
        {
            if (key is null || timing is null)
            {
                throw new DomainValidationException("Manifest entries must have a key and timing.");
            }

            if (!map.TryAdd(key, timing))
            {
                throw new DomainValidationException($"Manifest contains duplicate fragment '{key}'.");
            }
        }

        _entries = map.ToFrozenDictionary();
        _takes = map.Keys.GroupBy(k => k.Line).ToFrozenDictionary(g => g.Key, g => g.OrderBy(k => k.Take).ToArray());
    }

    /// <summary>Stable identifier of the voice pack.</summary>
    public string VoiceId { get; }

    /// <summary>BCP-47 language tag the pack is spoken in, for example <c>en-US</c> or <c>zh-Hans</c>; the structure is validated, not membership in the IANA registry.</summary>
    public string Locale { get; }

    /// <summary>Relative asset folder selected by the pack manifest, independent of its stable identifier.</summary>
    public string AssetFolder { get; }

    /// <summary>Number of fragments in the pack.</summary>
    public int Count => _entries.Count;

    /// <summary>All fragment keys in the pack, as recorded.</summary>
    public IEnumerable<AudioFragmentKey> Keys => _entries.Keys;

    /// <summary>True when the pack can speak <paramref name="key"/>, in its tone or another.</summary>
    public bool Contains(AudioFragmentKey key) => Takes(key).Count > 0;

    /// <summary>True when the pack has the line in the very tone asked for; for a key without a tone, in any tone.</summary>
    public bool HasTone(AudioFragmentKey key) => Takes(key) is [var first, ..] && (key.Tone is null || first.Tone == key.Tone);

    /// <summary>
    /// The recordings to choose from for <paramref name="key"/>, ordered by take: all takes of the line in its tone, otherwise those of the nearest other tone. A quiet
    /// line is never replaced by a command while anything else exists. Empty when the pack does not have the line.
    /// </summary>
    public IReadOnlyList<AudioFragmentKey> Takes(AudioFragmentKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!_takes.TryGetValue(key.Line, out var recorded))
        {
            return [];
        }

        foreach (var tone in Preference(key.Tone))
        {
            var inTone = recorded.Where(k => k.Tone == tone).ToArray();
            if (inTone.Length > 0)
            {
                return inTone;
            }
        }

        return [];
    }

    /// <summary>Finds the recording to play for <paramref name="key"/>: its take in <see cref="Takes"/>, otherwise the first one there.</summary>
    public bool TryResolve(AudioFragmentKey key, out AudioFragmentKey recorded)
    {
        var takes = Takes(key);
        recorded = takes.FirstOrDefault(k => k.Take == key.Take) ?? takes.FirstOrDefault()!;
        return recorded is not null;
    }

    /// <summary>
    /// The timing of the recording <see cref="TryResolve"/> picks. A key without a take may be played with any of them, so it gets the timing of the longest one.
    /// </summary>
    public bool TryGetTiming(AudioFragmentKey key, out AudioFragmentTiming timing)
    {
        var takes = Takes(key);
        if (takes.Count == 0)
        {
            timing = null!;
            return false;
        }

        timing = key.Take is null ? takes.Select(k => _entries[k]).MaxBy(t => t.Duration)! : _entries[takes.FirstOrDefault(k => k.Take == key.Take) ?? takes[0]];
        return true;
    }

    /// <summary>Returns the distinct keys from <paramref name="required"/> that this pack cannot speak, in first-seen order.</summary>
    public IReadOnlyList<AudioFragmentKey> FindMissing(IEnumerable<AudioFragmentKey> required)
    {
        ArgumentNullException.ThrowIfNull(required);
        return required.Where(k => !Contains(k)).Distinct().ToArray();
    }

    private static VoiceTone?[] Preference(VoiceTone? asked) => asked switch
    {
        VoiceTone.Normal => [VoiceTone.Normal, null, VoiceTone.Relaxing, VoiceTone.Energetic],
        VoiceTone.Relaxing => [VoiceTone.Relaxing, null, VoiceTone.Normal, VoiceTone.Energetic],
        VoiceTone.Energetic => [VoiceTone.Energetic, null, VoiceTone.Normal, VoiceTone.Relaxing],
        _ => [null, VoiceTone.Energetic, VoiceTone.Normal, VoiceTone.Relaxing],
    };

    private static string ValidateLocale(string locale)
    {
        Guard.NotBlank(locale, nameof(locale));
        var subtags = locale.Split('-');
        var valid = subtags[0].Length is >= 2 and <= 3 && subtags[0].All(char.IsAsciiLetter);
        foreach (var subtag in subtags.Skip(1))
        {
            valid &= subtag.Length is >= 1 and <= 8 && subtag.All(char.IsAsciiLetterOrDigit);
        }

        return valid ? locale : throw new DomainValidationException($"{nameof(locale)} '{locale}' is not a well-formed BCP-47 language tag.");
    }
}
